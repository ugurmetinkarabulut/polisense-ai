using Microsoft.ML;
using Microsoft.ML.Data;
using Microsoft.ML.Trainers;

namespace PoliSense.Core;

public sealed class RenewalExample
{
    public float DaysUntilExpiry { get; set; }
    public float PreviousDelays { get; set; }
    public float NotContacted { get; set; }
    public bool Label { get; set; }
}

public sealed class RenewalPrediction
{
    [ColumnName("PredictedLabel")]
    public bool Priority { get; set; }

    public float Probability { get; set; }
}

public record TrainingReport(int TrainCount, int TestCount, double Accuracy, double F1, double DateRuleAccuracy);

public static class RenewalModel
{
    private const int TrainingExampleCount = 480;
    private const int TestExampleCount = 120;
    private const int DateRuleDays = 14;
    private const int MaxPreviousDelays = 5;
    private const int MinDays = -15;
    private const int MaxDays = 60;

    public static TrainingReport Train(string modelPath)
    {
        var ml = new MLContext(seed: 42);
        var train = SyntheticExamples(count: TrainingExampleCount, seed: 42);
        var test = SyntheticExamples(count: TestExampleCount, seed: 127);
        var trainingData = ml.Data.LoadFromEnumerable(train);
        var testData = ml.Data.LoadFromEnumerable(test);

        // Üç girdi sütununu birleştir, aynı ölçeğe getir ve ikili sınıflandırıcıyı eğit.
        var pipeline = ml.Transforms.Concatenate("RawFeatures",
                nameof(RenewalExample.DaysUntilExpiry), nameof(RenewalExample.PreviousDelays),
                nameof(RenewalExample.NotContacted))
            .Append(ml.Transforms.NormalizeMinMax("Features", "RawFeatures"))
            .Append(ml.BinaryClassification.Trainers.SdcaLogisticRegression(
                new SdcaLogisticRegressionBinaryTrainer.Options { NumberOfThreads = 1 }));
        var model = pipeline.Fit(trainingData);

        // Modelin daha önce görmediği örneklerde hem tahmini hem 14 gün kuralını ölç.
        var predictions = model.Transform(testData);
        var metrics = ml.BinaryClassification.Evaluate(predictions);
        var correctDateRuleCount = test.Count(row => (row.DaysUntilExpiry <= DateRuleDays) == row.Label);
        var dateRuleAccuracy = (double)correctDateRuleCount / test.Length;

        ml.Model.Save(model, trainingData.Schema, modelPath);
        return new TrainingReport(train.Length, test.Length, metrics.Accuracy, metrics.F1Score, dateRuleAccuracy);
    }

    public static RenewalPrediction Predict(string modelPath, PolicyRow policy, DateOnly today)
    {
        var ml = new MLContext();
        var model = ml.Model.Load(modelPath, out _);
        using var engine = ml.Model.CreatePredictionEngine<RenewalExample, RenewalPrediction>(model);
        // Tahmin sırasında tekrar eğitim yapılmaz. Sadece üç girdi modele verilir.
        var daysUntilExpiry = policy.ExpiresOn.DayNumber - today.DayNumber;
        var input = new RenewalExample
        {
            DaysUntilExpiry = Math.Clamp(daysUntilExpiry, MinDays, MaxDays),
            PreviousDelays = Math.Min(policy.PreviousRenewalDelays, MaxPreviousDelays),
            NotContacted = policy.Contacted ? 0 : 1
        };
        return engine.Predict(input);
    }

    private static RenewalExample[] SyntheticExamples(int count, int seed)
    {
        var random = new Random(seed);
        var examples = new RenewalExample[count];

        for (var i = 0; i < count; i++)
        {
            var days = random.Next(MinDays, MaxDays + 1);
            var delays = random.Next(0, MaxPreviousDelays + 1);
            var notContacted = random.Next(0, 2);
            // Etiket, gerçek bir yenileme sonucu değil, kurmaca bir takip senaryosudur.
            var score = 0.9 - 0.075 * days + 0.55 * delays + 0.8 * notContacted;
            var probability = 1 / (1 + Math.Exp(-score));
            examples[i] = new RenewalExample
            {
                DaysUntilExpiry = days, PreviousDelays = delays, NotContacted = notContacted,
                Label = random.NextDouble() < probability
            };
        }

        return examples;
    }
}
