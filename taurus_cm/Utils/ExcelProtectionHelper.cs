using OfficeOpenXml;

namespace taurus_cm.Utils
{
    public static class ExcelProtectionHelper
    {
        private const string DefaultPassword = "RH_SoloLectura";

        public static void ProtegerLibroSoloLectura(ExcelPackage package)
        {
            foreach (var worksheet in package.Workbook.Worksheets)
            {
                ProtegerHojaSoloLectura(worksheet);
            }

            package.Workbook.Protection.LockStructure = true;
            package.Workbook.Protection.SetPassword(DefaultPassword);
        }

        public static void ProtegerHojaSoloLectura(ExcelWorksheet worksheet)
        {
            worksheet.Cells.Style.Locked = true;
            worksheet.Protection.IsProtected = true;
            worksheet.Protection.SetPassword(DefaultPassword);
            worksheet.Protection.AllowAutoFilter = true;
            worksheet.Protection.AllowEditObject = true;
            worksheet.Protection.AllowFormatColumns = true;
            worksheet.Protection.AllowFormatRows = true;
            worksheet.Protection.AllowSelectLockedCells = true;
            worksheet.Protection.AllowSelectUnlockedCells = true;
        }
    }
}
