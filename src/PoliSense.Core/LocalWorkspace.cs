namespace PoliSense.Core;

public static class LocalWorkspace
{
    public static (PolicyBook Book, string ModelPath) Open()
    {
        var root = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "PoliSenseAI", "v2");
        var book = new PolicyBook(Path.Combine(root, "policies.db"));
        book.Initialize();
        var modelPath = Path.Combine(root, "renewal-model.zip");
        if (!File.Exists(modelPath))
        {
            var temporaryPath = Path.Combine(root, $"{Guid.NewGuid():N}.tmp");
            try
            {
                RenewalModel.Train(temporaryPath);
                File.Move(temporaryPath, modelPath, overwrite: true);
            }
            finally { File.Delete(temporaryPath); }
        }
        return (book, modelPath);
    }
}
