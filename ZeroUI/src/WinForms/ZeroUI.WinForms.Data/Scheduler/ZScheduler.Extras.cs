using System.Text;

namespace ZeroUI.WinForms.Data
{
    public partial class ZScheduler
    {
        /// <summary>
        /// Exports a compact JSON snapshot of the current view mode and selected date.
        /// </summary>
        public string SaveLayoutToJson()
        {
            var sb = new StringBuilder();
            sb.Append("{\"view\":\"").Append(ActiveView).Append("\",");
            sb.Append("\"date\":\"").Append(CurrentDate.ToString("yyyy-MM-dd")).Append("\"}");
            return sb.ToString();
        }
    }
}
