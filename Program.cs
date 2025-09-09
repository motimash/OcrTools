// See https://aka.ms/new-console-template for more information
using Ocrfiles;
using System.Net.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Configuration;
using System.Diagnostics;
using System.IO;

//setup appsettings.json file.

static IConfigurationRoot BuildConfig()
{
    return new ConfigurationBuilder()
        .SetBasePath(AppContext.BaseDirectory)
        .AddJsonFile("appsettings.json", optional: false, reloadOnChange: false)
        .AddJsonFile($"appsettings.{Environment.GetEnvironmentVariable("DOTNET_ENVIRONMENT")}.json", optional: true)
        .Build();
}

var config = BuildConfig();
//start file
var Filecontent = new List<string>();

//setup leadtools license.
var baseDir = AppContext.BaseDirectory;
var licPath = Path.Combine(baseDir, "license", "LEADTOOLS.lic");
var keyPath = Path.Combine(baseDir, "license", "LEADTOOLS.lic.key");

var devKey = File.ReadAllText(keyPath);
Leadtools.RasterSupport.SetLicense(licPath, devKey);
if (Leadtools.RasterSupport.KernelExpired)
{
    Console.WriteLine("License is not valid or has expired.");
    Filecontent.Add("License is not valid or has expired.");
}
else
{
    Console.WriteLine("License applied successfully.");
    Filecontent.Add("License applied successfully.");
}

//start running the app.
Console.WriteLine("start ocr!");
Filecontent.Add("start ocr!");
var sw = Stopwatch.StartNew();
await OcrService.RunOcr(config, Filecontent);
sw.Stop();

Console.WriteLine($"Processing time: {sw.Elapsed:hh\\:mm\\:ss}");
Filecontent.Add($"Processing time: {sw.Elapsed:hh\\:mm\\:ss}");
var FilePath = config.GetSection("FilePath").Value;
File.WriteAllLines(FilePath, Filecontent);

Console.ReadKey();