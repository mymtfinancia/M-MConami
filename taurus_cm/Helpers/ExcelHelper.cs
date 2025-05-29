using OfficeOpenXml;
using OfficeOpenXml.Table;

namespace taurus_cm.Helpers
{
    public static class ExcelHelper
    {
        public const string NUMBER_PRECISION_0_FORMAT = "#,##0";
        public const string NUMBER_PRECISION_2_FORMAT = "#,##0.00";
        public const string NUMBER_PRECISION_4_FORMAT = "#,##0.0000";
        public const string SHORTDATE_FORMAT = "dd/mm/yyyy";
        public const string HOURS_FORMAT = "h:mm:ss AM/PM";
        public static void SetColumnsFormat(ExcelWorksheet sheet, ExcelTable table, int[] columnsIndexes, string format, RowFunctions rowFunction)
        {
            foreach (int index in columnsIndexes)
            {
                sheet.Column(index).Style.Numberformat.Format = format;
                if (table is not null) table.Columns[index - 1].TotalsRowFunction = rowFunction;
            }
                
        }
        public static void FormatTotalsRow(ExcelWorksheet sheet, ExcelTable table, int columnIndex, string format)
        {
            int totalRow = table.Address.End.Row; // Última fila de la tabla (donde está el total)
            var totalCell = sheet.Cells[totalRow, columnIndex]; 
            totalCell.Style.Numberformat.Format = format;
        }

    }
}
