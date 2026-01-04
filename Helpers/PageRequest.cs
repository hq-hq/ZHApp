// PageRequest.cs
namespace ZHApp.Helpers
{
    public class PageRequest
    {
        public int PageIndex { get; set; } = 1;
        public int PageSize { get; set; } = 20;
        public string SearchText { get; set; }
        public string StatusFilter { get; set; } // "all", "online", "offline"
        public bool? HasAlarm { get; set; }
        public string SortField { get; set; }
        public bool SortDescending { get; set; }
    }
}