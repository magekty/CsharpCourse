record ImageEntry(string FileName, PixelImage? Image, string Error);

static class ImageFolder
{
    public static List<ImageEntry> Load(string folder)
    {
        var entries = new List<ImageEntry>();
        if (!Directory.Exists(folder)) return entries;
        string[] files = Directory.GetFiles(folder, "*.bmp");
        Array.Sort(files, StringComparer.OrdinalIgnoreCase);
        foreach (string path in files)
        {
            string name = Path.GetFileName(path);
            byte[] bytes = File.ReadAllBytes(path);
            Rgb[,]? pixels = BmpLoader.Read(bytes, out string error);
            PixelImage? image = pixels == null ? null : new PixelImage(pixels);
            entries.Add(new ImageEntry(name, image, error));
        }
        return entries;
    }
}