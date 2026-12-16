using System;
using System.Collections.Generic;

namespace AuraWall
{
    public class ConverterSettings
    {
        public int Quality { get; set; } // 1..100
        public int MaxWidth { get; set; } // 0 = original
        public bool MoveOriginalToTrash { get; set; }
        public bool PreserveModifiedDate { get; set; }
        public string OutputDir { get; set; } // empty = alongside original
        public List<string> DisabledDomains { get; set; }

        public ConverterSettings()
        {
            Quality = 88;
            MaxWidth = 0;
            MoveOriginalToTrash = false;
            PreserveModifiedDate = true;
            OutputDir = "";
            DisabledDomains = new List<string>();
        }
    }

    public class EngineStatusInfo
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public string Description { get; set; }
        public bool Installed { get; set; }
        public string ExecutablePath { get; set; }
        public string Version { get; set; }
        public bool CanAutoInstall { get; set; }
        public bool IsDownloading { get; set; }
        public int DownloadProgress { get; set; }
        public string DownloadSpeed { get; set; }
        public string DownloadEta { get; set; }
        public string DownloadUrl { get; set; }
        public string HomeUrl { get; set; }
    }

    public class FormatRouteStep
    {
        public string FromExt { get; set; }
        public string ToExt { get; set; }
        public string EngineId { get; set; } // "builtin" | "ffmpeg" | "7zip" | "libreoffice" | "ghostscript" | "pandoc" | "calibre"
    }

    public class FormatTargetInfo
    {
        public string Ext { get; set; }
        public string Domain { get; set; }
        public string Label { get; set; }
        public List<string> Route { get; set; }
        public string RequiredEngine { get; set; }
        public bool EngineReady { get; set; }
    }

    public class ConvertJobOptions
    {
        public string TargetFormat { get; set; }
        public int Quality { get; set; }
        public int MaxWidth { get; set; }
        public bool Grayscale { get; set; }
        public int RotateDeg { get; set; }
        public bool FlipH { get; set; }
        public bool StripMetadata { get; set; }
        public bool MoveOriginalToTrash { get; set; }
        public bool PreserveModifiedDate { get; set; }
        public string OutputDir { get; set; }
        public string AggregateMode { get; set; } // "" | "merge_pdf" | "merge_zip"
        public string ArchivePassword { get; set; } // wiped from memory right after archive op
        public int PdfNUp { get; set; } // 0 = off, 2 / 4 / 6 / 9 pages per sheet

        public ConvertJobOptions()
        {
            Quality = 88;
            PreserveModifiedDate = true;
            OutputDir = "";
            AggregateMode = "";
            ArchivePassword = "";
            PdfNUp = 0;
        }
    }

    public class ConvertJobItem
    {
        public string Id { get; set; }
        public string SourcePath { get; set; }
        public string FileName { get; set; }
        public string SourceExt { get; set; }
        public string TargetFormat { get; set; }
        public string OutputPath { get; set; }
        public string Status { get; set; } // "queued" | "running" | "done" | "error"
        public int Progress { get; set; } // 0..100
        public string RouteText { get; set; }
        public string ErrorMessage { get; set; }
        public long SourceBytes { get; set; }
        public long OutputBytes { get; set; }

        public ConvertJobItem()
        {
            Id = "job_" + Guid.NewGuid().ToString("N").Substring(0, 8);
            Status = "queued";
            RouteText = "";
            ErrorMessage = "";
        }
    }
}
