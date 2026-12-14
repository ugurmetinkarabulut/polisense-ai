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
    public static TrainingReport Train(string modelPath)
    {
        var ml = new MLContext(seed: 42);
        var train = SyntheticExamples(count: 480, seed: 42);
        var test = SyntheticExamples(count: 120, seed: 127);
        var data = ml.Data.LoadFromEnumerable(train);
        var pipeline = ml.Transforms.Concatenate("RawFeatures",
                nameof(RenewalExample.DaysUntilExpiry), nameof(RenewalExample.PreviousDelays),
                nameof(RenewalExample.NotContacted))
            .Append(ml.Transforms.NormalizeMinMax("Features", "RawFeatures"))
            .Append(ml.BinaryClassification.Trainers.SdcaLogisticRegression(
                new SdcaLogisticRegressionBinaryTrainer.Options { NumberOfThreads = 1 }));
        var model = pipeline.Fit(data);
        var metrics = ml.BinaryClassification.Evaluate(model.Transform(ml.Data.LoadFromEnumerable(test)));
        ml.Model.Save(model, data.Schema, modelPath);
        var baseline = test.Count(row => (row.DaysUntilExpiry <= 14) == row.Label) / (double)test.Length;
        return new(train.Length, test.Length, metrics.Accuracy, metrics.F1Score, baseline);
    }

    public static RenewalPrediction Predict(string modelPath, PolicyRow policy, DateOnly today)
    {
        var ml = new MLContext();
        var model = ml.Model.Load(modelPath, out _);
        using var engine = ml.Model.CreatePredictionEngine<RenewalExample, RenewalPrediction>(model);
        return engine.Predict(new RenewalExample
        {
            DaysUntilExpiry = Math.Clamp(policy.ExpiresOn.DayNumber - today.DayNumber, -15, 60),
            PreviousDelays = Math.Min(policy.PreviousRenewalDelays, 5),
            NotContacted = policy.Contacted ? 0 : 1
        });
    }

    private static RenewalExample[] SyntheticExamples(int count, int seed)
    {
        var random = new Random(seed);
        return Enumerable.Range(0, count).Select(_ =>
        {
            var days = random.Next(-15, 61);
            var delays = random.Next(0, 6);
            var notContacted = random.Next(0, 2);
            // Etiket, gerçek bir yenileme sonucu değil, kurmaca bir takip senaryosudur.
            var score = 0.9 - 0.075 * days + 0.55 * delays + 0.8 * notContacted;
            var probability = 1 / (1 + Math.Exp(-score));
            return new RenewalExample
            {
                DaysUntilExpiry = days, PreviousDelays = delays, NotContacted = notContacted,
                Label = random.NextDouble() < probability
            };
        }).ToArray();
    }
}
