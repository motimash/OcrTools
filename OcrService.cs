using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Dapper;
using Microsoft.Data.SqlClient;
using System.Net.Http;
using System.Net.Http.Headers;
using Microsoft.AspNetCore.StaticFiles;
using System.Text;
using Leadtools.Codecs;
using Leadtools.Caching;
using Leadtools.Barcode;
using Leadtools.Document;
using Leadtools.Ocr;
using Microsoft.Extensions.Configuration;


namespace Ocrfiles
{
    public class OcrService
    {
        public static int ImageCount { get; set; }
        public static int PCfileCount { get; set; }
        public async static Task RunOcr(IConfiguration config, List<string> filecontent)
        {
            try
            {
                using (SqlConnection conn = new SqlConnection(config.GetConnectionString("Default")))
                {
                    await conn.OpenAsync();
                    await OcrPcFilePointer(conn, filecontent);
                    await OcrImgFilePointer(conn, filecontent);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Please correct the error and run again: Error: {ex.Message}");
                filecontent.Add($"Please correct the error and run again: Error: {ex.Message}");
                return;
            }
            Console.WriteLine("-----------------------Summary-----------------------------");
            filecontent.Add("-----------------------Summary-----------------------------");
            Console.WriteLine($"Ocr {ImageCount} Images files and {PCfileCount} PC files!");
            filecontent.Add($"Ocr {ImageCount} Images files and {PCfileCount} PC files!");
        }

        private static async Task OcrPcFilePointer(SqlConnection conn, List<string> filecontent)
        {
            var file = conn.Query<OcrFileRecord>(SqlQueries(Queries.GetPcFiles));
            int counter = 0;
            foreach (var item in file.ToList())
            {
                if (!item.AddedToOCR)
                {
                    Console.WriteLine($"Processing file {item.FullPath}");
                    filecontent.Add($"Processing file {item.FullPath}");
                    var col = OCRFullText(item.FullPath);
                    if (col.success)
                    {

                        //create random file name
                        string extension = Path.GetExtension(item.FileName);
                        string randomName = Guid.NewGuid().ToString("N");
                        string newFileName = randomName + extension;
                        //get the id filed type
                        var keyfield = item.IdFieldName.Split(".")[1];
                        var tablename = item.IdFieldName.Split(".")[0];
                        //check if key is string or int string keyfield, string tablename, SqlConnection conn, string IndexTableId)
                        var IndexTableId = GetKeyFieldTypeValue(keyfield, tablename, conn, item.IndexTableId);

                        //insert first row with no data
                        var InsertFirstProps = new
                        {
                            IndexType = 1,
                            IndexTableName = item.IndexTable,
                            IndexFieldName = 0,
                            IndextableId = IndexTableId,
                            IndexData = newFileName,
                            OrphanType = 0,
                            RecordVersion = item.RecordVersion,
                            PageNumber = 1,
                            AttachmentNumber = item.AttachmentNumber
                        };
                        await conn.ExecuteAsync(SqlQueries(Queries.InsertSLindexer), InsertFirstProps);
                        await conn.ExecuteAsync(SqlQueries(Queries.InsertSLIndexercache), InsertFirstProps);
                        //insert data by page
                        foreach (DataList c in col.Datalist)
                        {
                            var InsertProps = new
                            {
                                IndexType = 6,
                                IndexTableName = item.IndexTable,
                                IndexFieldName = "Body",
                                IndextableId = IndexTableId,
                                IndexData = c.Data,
                                OrphanType = 0,
                                RecordVersion = item.RecordVersion,
                                PageNumber = c.Page,
                                AttachmentNumber = item.AttachmentNumber
                            };

                            await conn.ExecuteAsync(SqlQueries(Queries.InsertSLindexer), InsertProps);
                            await conn.ExecuteAsync(SqlQueries(Queries.InsertSLIndexercache), InsertProps);

                        }
                        Console.WriteLine($"File: {item.FileName} OCR and inserted data successfuly!");
                        filecontent.Add($"File: {item.FileName} OCR and inserted data successfuly!");
                        counter++;
                    }
                    else
                    {
                        Console.WriteLine($"We couldn't Ocr this file: {item.FullPath}, Msg: {col.message}");
                        filecontent.Add($"We couldn't Ocr this file: {item.FullPath}, Msg: {col.message}");
                    }
                    //update pointer id
                    await conn.ExecuteAsync(SqlQueries(Queries.UpdatePcfileAddedToOcr), new { pointerId = item.PointerId });
                }
                Console.WriteLine("-------------------------------------------------------------------");
                filecontent.Add("-------------------------------------------------------------------");
            }
            PCfileCount = counter;
        }

        private static async Task OcrImgFilePointer(SqlConnection conn, List<string> filecontent)
        {
            var file = conn.Query<OcrFileRecord>(SqlQueries(Queries.GetImageFiles));
            int counter = 0;
            foreach (var item in file.ToList())
            {
                if (!item.AddedToOCR)
                {
                    Console.WriteLine($"Processing file {item.FullPath}");
                    filecontent.Add($"Processing file {item.FullPath}");
                    var col = OCRFullText(item.FullPath);
                    if (col.success)
                    {

                        //create random file name
                        string extension = Path.GetExtension(item.FileName);
                        string randomName = Guid.NewGuid().ToString("N");
                        string newFileName = randomName + extension;
                        //get the id filed type
                        var keyfield = item.IdFieldName.Split(".")[1];
                        var tablename = item.IdFieldName.Split(".")[0];
                        //here we check if the key is string or int and parse the value automatically
                        var IndexTableId = GetKeyFieldTypeValue(keyfield, tablename, conn, item.IndexTableId);
                        //insert first row with no data
                        var InsertFirstProps = new
                        {
                            IndexType = 1,
                            IndexTableName = item.IndexTable,
                            IndexFieldName = 0,
                            IndextableId = IndexTableId,
                            IndexData = newFileName,
                            OrphanType = 0,
                            RecordVersion = item.RecordVersion,
                            PageNumber = 1,
                            AttachmentNumber = item.AttachmentNumber
                        };
                        await conn.ExecuteAsync(SqlQueries(Queries.InsertSLindexer), InsertFirstProps);
                        await conn.ExecuteAsync(SqlQueries(Queries.InsertSLIndexercache), InsertFirstProps);
                        //insert data by page
                        foreach (DataList c in col.Datalist)
                        {
                            var InsertProps = new
                            {
                                IndexType = 5,
                                IndexTableName = item.IndexTable,
                                IndexFieldName = "Body",
                                IndextableId = IndexTableId,
                                IndexData = c.Data,
                                OrphanType = 0,
                                RecordVersion = item.RecordVersion,
                                PageNumber = c.Page,
                                AttachmentNumber = item.AttachmentNumber
                            };

                            await conn.ExecuteAsync(SqlQueries(Queries.InsertSLindexer), InsertProps);
                            await conn.ExecuteAsync(SqlQueries(Queries.InsertSLIndexercache), InsertProps);

                        }
                        Console.WriteLine($"File: {item.FileName} OCR and inserted data successfuly!");
                        filecontent.Add($"File: {item.FileName} OCR and inserted data successfuly!");
                        counter++;
                    }
                    else
                    {
                        Console.WriteLine($"We couldn't Ocr this file: {item.FullPath}, Msg: {col.message}");
                        filecontent.Add($"We couldn't Ocr this file: {item.FullPath}, Msg: {col.message}");
                    }
                    //update pointer id
                    await conn.ExecuteAsync(SqlQueries(Queries.UpdateImgFileAddedToOcr), new { pointerId = item.PointerId });
                }
                Console.WriteLine("-------------------------------------------------------------------");
                filecontent.Add("-------------------------------------------------------------------");

            }
            ImageCount = counter;
        }

        public static CollectData OCRFullText(string filePath)
        {
            //if (string.IsNullOrWhiteSpace(filePath) || !File.Exists(filePath))
            //throw new FileNotFoundException("File is required or does not exist.", filePath);

            var sb = new StringBuilder();
            var dd = new CollectData();
            try
            {
                using var codecs = new RasterCodecs();
                InitCodecs(codecs);

                using var ocrEngine = CreateOCREngine(codecs);

                // Get file info (total pages)
                using var info = codecs.GetInformation(filePath, true);

                if (info.TotalPages < 1)
                {
                    dd.message = "No pages found!";
                    dd.success = false;
                    return dd;
                }


                // OCR each page
                for (int page = 1; page <= info.TotalPages; page++)
                {
                    using var rasterImage = codecs.Load(filePath, page);
                    using var ocrPage = ocrEngine.CreatePage(rasterImage, OcrImageSharingMode.None);

                    ocrPage.AutoPreprocess(
                        OcrAutoPreprocessPageCommand.Deskew |
                        OcrAutoPreprocessPageCommand.Invert,
                        null
                    );

                    ocrPage.Recognize(null);

                    string pageText = ocrPage.GetText(-1) ?? string.Empty;

                    // Append text
                    sb.AppendLine(pageText);
                    sb.AppendLine();
                    dd.Datalist.Add(new DataList { Page = page, Data = sb.ToString() });
                }
            }
            catch (Exception ex)
            {
                dd.message = ex.Message;
                dd.success = false;
                return dd;
            }

            dd.success = true;
            return dd;
        }

        private static IOcrEngine CreateOCREngine(RasterCodecs codecs)
        {
            var baseDir = AppContext.BaseDirectory;
            string runtimeDirectory = $"{baseDir}/OcrLEADRuntime";
            IOcrEngine ocrEngine = OcrEngineManager.CreateEngine(OcrEngineType.LEAD);
            ocrEngine.Startup(codecs, null, null, runtimeDirectory);
            try
            {
                //var pathDir = @"C:\inetpub\wwwroot\TAB\Web Access\OcrAdvantageRuntime";
                ocrEngine.Startup(codecs, null, null, runtimeDirectory);
                return ocrEngine;
            }
            catch (Exception ex)
            {
                if (ocrEngine != null) ocrEngine.Dispose();
                throw new Exception($"{ex.Message} + The OCR Engine could not be started. This application will continue to run, but without OCR functionality.");
            }
            return ocrEngine;
        }
        public static void InitCodecs(RasterCodecs codecs)
        {
            int resolution = 300;
            codecs.Options.Wmf.Load.XResolution = resolution;
            codecs.Options.Wmf.Load.YResolution = resolution;
            codecs.Options.RasterizeDocument.Load.XResolution = resolution;
            codecs.Options.RasterizeDocument.Load.YResolution = resolution;
        }

        private static string SqlQueries(Queries query)
        {
            string QuerySelected = String.Empty;
            switch (query)
            {
                case Queries.GetPcFiles:
                    QuerySelected = @"SELECT
                        t.TableName AS IndexTable,
                        ul.IndexTableId,
                        ISNULL(ul.AttachmentNumber, 1) AS AttachmentNumber,
                        tr.Id AS TrackablesId,
                        tr.RecordVersion,
                        a.PageNumber AS PageNumber,
                        tr.RecordTypesId AS RecordType,
                        tr.Orphan,
                        tr.CheckedOut,
                        tr.CheckedOutDate,
                        tr.CheckedOutUser,
                        tr.CheckedOutUserId,
                        tr.CheckedOutFolder,
                        tr.CheckedOutIP,
                        tr.CheckedOutMAC,
                        tr.OfficialRecord,
                        v.ImageTableName AS ImageTableName,
                        [System].RenameOnScan AS RenameOnScan,
                        a.ScanDirectoriesId,
                        a.[FileName],
                        a.PointerId AS PointerId,
                        a.OrgFullPath,
                        a.OrgFileName,
                        [System].PrintImageFooter AS PrintImageFooter,
                        t.UserName AS TableUserName,
                        t.OfficialRecordHandling AS OfficialRecordHandling,
                        sa.PhysicalDriveLetter + CAST(v.PathName AS VARCHAR(260)) + ISNULL(d.Path,'') + '/' + a.[FileName] AS FullPath,
                        t.IdFieldName,
                        t.DescFieldPrefixOne,
                        t.DescFieldPrefixTwo,
                        t.DescFieldNameOne,
                        t.DescFieldNameTwo,
                        a.ScanBatchesId AS ScanBatchesId,
                        a.ScanSequence AS ScanSequence,
                        sb.BatchStartDateTime AS ScanDate,
                        sb.PageCount AS ScanPageCount,
                        sb.DocumentCount,
                        sb.BelowDeleteSizeCount,
                        sb.RescannedCount,
                        sb.AutoIndexedCount,
                        sb.LastScanSequence,
                        sb.ScanRulesIdUsed,
                        sb.UserName AS ScanUserName
                    FROM
                    (
                        SELECT
                            CAST(OrgFullPath AS VARCHAR(260)) AS OrgFullPath,
                            OrgFileName,
                            PCFilesPointers.Id AS PointerId,
                            TrackablesId,
                            TrackablesRecordVersion,
                            ScanDirectoriesId,
                            PageNumber,
                            1 AS [PageCount],
                            [FileName],
                            ScanBatchesId,
                            ScanSequence,
                            AddedToOCR
                        FROM PCFilesPointers
                    ) AS a
                    INNER JOIN Directories        d  ON a.ScanDirectoriesId         = d.Id
                    INNER JOIN Volumes            v  ON d.VolumesId                 = v.Id
                    INNER JOIN SystemAddresses    sa ON v.SystemAddressesId         = sa.Id
                    INNER JOIN Trackables         tr ON a.TrackablesRecordVersion   = tr.RecordVersion
                                                    AND a.TrackablesId              = tr.Id
                    INNER JOIN UserLinks          ul ON tr.Id                       = ul.TrackablesId
                    INNER JOIN Tables             t  ON ul.IndexTable               = t.TableName
                    LEFT  JOIN ScanBatches        sb ON sb.Id                       = a.ScanBatchesId
                    CROSS JOIN [System]
                    WHERE a.AddedToOCR = 0;
                    ";
                    break;
                case Queries.GetImageFiles:
                    QuerySelected = @"SELECT
                            t.TableName AS IndexTable,
                            ul.IndexTableId,
                            ISNULL(ul.AttachmentNumber, 1) AS AttachmentNumber,
                            tr.Id AS TrackablesId,
                            tr.RecordVersion,
                            a.PageNumber AS PageNumber,
                            tr.RecordTypesId AS RecordType,
                            tr.Orphan,
                            tr.CheckedOut,
                            tr.CheckedOutDate,
                            tr.CheckedOutUser,
                            tr.CheckedOutUserId,
                            tr.CheckedOutFolder,
                            tr.CheckedOutIP,
                            tr.CheckedOutMAC,
                            tr.OfficialRecord,
                            v.ImageTableName AS ImageTableName,
                            [System].RenameOnScan AS RenameOnScan,
                            a.ScanDirectoriesId,
                            a.[FileName],
                            a.PointerId AS PointerId,
                            a.OrgFullPath,
                            a.OrgFileName,
                            [System].PrintImageFooter AS PrintImageFooter,
                            t.UserName AS TableUserName,
                            t.OfficialRecordHandling AS OfficialRecordHandling,
                            sa.PhysicalDriveLetter + CAST(v.PathName AS VARCHAR(260)) + ISNULL(d.Path,'') + '/' + a.[FileName] AS FullPath,
                            t.IdFieldName,
                            t.DescFieldPrefixOne,
                            t.DescFieldPrefixTwo,
                            t.DescFieldNameOne,
                            t.DescFieldNameTwo,
                            a.ScanBatchesId AS ScanBatchesId,
                            a.ScanSequence AS ScanSequence,
                            sb.BatchStartDateTime AS ScanDate,
                            sb.PageCount AS ScanPageCount,
                            sb.DocumentCount,
                            sb.BelowDeleteSizeCount,
                            sb.RescannedCount,
                            sb.AutoIndexedCount,
                            sb.LastScanSequence,
                            sb.ScanRulesIdUsed,
                            sb.UserName AS ScanUserName
                        FROM
                        (
                            SELECT
                                CAST(OrgFullPath AS VARCHAR(260)) AS OrgFullPath,
                                OrgFileName,
                                ImagePointers.Id AS PointerId,
                                TrackablesId,
                                TrackablesRecordVersion,
                                ScanDirectoriesId,
                                PageNumber,
                                [PageCount],
                                [FileName],
                                ScanBatchesId,
                                ScanSequence,
                                AddedToOCR
                            FROM ImagePointers
                        ) AS a
                        INNER JOIN Directories      d  ON a.ScanDirectoriesId      = d.Id
                        INNER JOIN Volumes          v  ON d.VolumesId             = v.Id
                        INNER JOIN SystemAddresses  sa ON v.SystemAddressesId     = sa.Id
                        INNER JOIN Trackables       tr ON a.TrackablesRecordVersion = tr.RecordVersion
                                                    AND a.TrackablesId          = tr.Id
                        INNER JOIN UserLinks        ul ON tr.Id                   = ul.TrackablesId
                        INNER JOIN Tables           t  ON ul.IndexTable           = t.TableName
                        LEFT  JOIN ScanBatches      sb ON sb.Id                   = a.ScanBatchesId
                        CROSS JOIN [System]
                        WHERE a.AddedToOCR = 0;
                        ";
                    break;
                case Queries.InsertSLindexer:
                    QuerySelected = @"Insert into SLindexer (IndexType, IndexTableName, IndexFieldName, IndexTableId, IndexData, OrphanType,RecordVersion, PageNumber, AttachmentNumber)
                                    Values (@IndexType, @IndexTableName, @IndexFieldName, @IndextableId, @IndexData, @OrphanType, @RecordVersion, @PageNumber, @AttachmentNumber) ";
                    break;
                case Queries.InsertSLIndexercache:
                    QuerySelected = @"Insert into SLIndexercache (IndexType, IndexTableName, IndexFieldName, IndexTableId, IndexData, OrphanType,RecordVersion, PageNumber, AttachmentNumber)
                                        Values (@IndexType, @IndexTableName, @IndexFieldName, @IndextableId, @IndexData, @OrphanType, @RecordVersion, @PageNumber, @AttachmentNumber) ";
                    break;
                case Queries.UpdatePcfileAddedToOcr:
                    QuerySelected = @"update PCFilesPointers set AddedToOCR = 1 where Id = @pointerId ";
                    break;
                case Queries.UpdateImgFileAddedToOcr:
                    QuerySelected = @"update ImagePointers set AddedToOCR = 1 where Id = @pointerId";
                    break;
            }

            return QuerySelected;
        }
        private static string GetKeyFieldTypeValue(string keyfield, string tablename, SqlConnection conn, string IndexTableId)
        {
            string IndexIdReturn = IndexTableId;
            var t = conn.ExecuteScalar($"SELECT TOP 1 {keyfield} FROM {tablename}");
            if (t.GetType().FullName == "System.Int32")
            {
                var tempid = Convert.ToInt32(IndexTableId);
                IndexIdReturn = Convert.ToString(tempid);
            }
            return IndexIdReturn;
        }

        //not in use
        public async static Task<(string, bool)> CallOCRService(HttpClient client, string filePath)
        {
            var apiUrl = Environment.GetEnvironmentVariable("ApiUrl");
            // Try to guess content type from file extension
            var provider = new FileExtensionContentTypeProvider();
            if (!provider.TryGetContentType(filePath, out var contentType))
            {
                // fallback if unknown
                contentType = "application/octet-stream";
            }

            // Build multipart content
            using var form = new MultipartFormDataContent();
            await using var fs = File.OpenRead(filePath);
            var streamContent = new StreamContent(fs);
            streamContent.Headers.ContentType = new MediaTypeHeaderValue(contentType);

            // "file" must match the IFormFile parameter name in your endpoint
            form.Add(streamContent, "file", Path.GetFileName(filePath));

            // Call your endpoint
            var response = await client.PostAsync($"{apiUrl}/Ocr/GetFullText", form);
            if (!response.IsSuccessStatusCode)
            {
                var err = await response.Content.ReadAsStringAsync();
                return (err, false);
            }
            response.EnsureSuccessStatusCode();

            // Get OCR text
            string result = await response.Content.ReadAsStringAsync();
            return (result, true);
        }
    }
    public enum Queries
    {
        GetPcFiles,
        GetImageFiles,
        InsertSLindexer,
        InsertSLIndexercache,
        UpdatePcfileAddedToOcr,
        UpdateImgFileAddedToOcr

    }
}