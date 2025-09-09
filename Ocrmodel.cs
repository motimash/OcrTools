namespace Ocrfiles
{
    public class OcrFileRecord
    {
        public string IndexTable { get; set; }
        public string IndexTableId { get; set; }
        public int AttachmentNumber { get; set; }
        //public Attachments a { get; set; }
        public int TrackablesRecordVersion { get; set; }
        public int PageCount { get; set; }
        public bool AddedToOCR { get; set; }
        public int TrackablesId { get; set; }
        public int RecordVersion { get; set; }
        public int PageNumber { get; set; }
        public int RecordType { get; set; }

        public string ImageTableName { get; set; }
        public bool RenameOnScan { get; set; }

        public int ScanDirectoriesId { get; set; }
        public string FileName { get; set; }
        public int PointerId { get; set; }
        public string OrgFullPath { get; set; }
        public string OrgFileName { get; set; }
        public bool PrintImageFooter { get; set; }

        public string TableUserName { get; set; }
        public string OfficialRecordHandling { get; set; }

        public string FullPath { get; set; }

        public string IdFieldName { get; set; }
        public string DescFieldPrefixOne { get; set; }
        public string DescFieldPrefixTwo { get; set; }
        public string DescFieldNameOne { get; set; }
        public string DescFieldNameTwo { get; set; }
    }

    public class Attachments
    {
        public int TrackablesRecordVersion { get; set; }
        public int PageCount { get; set; }
        public bool AddedToOCR { get; set; }
    }

    public class CollectData
    {
        public CollectData()
        {
            Datalist = new List<DataList>();
        }
        public bool success { get; set; }
        public string message { get; set; }
        public List<DataList> Datalist { get; set; }
    }
    public class DataList
    {
        public string Data { get; set; }
        public int Page { get; set; }
    }
}