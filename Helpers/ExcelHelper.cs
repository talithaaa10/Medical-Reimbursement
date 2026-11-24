using Microsoft.AspNetCore.Hosting;
using NPOI.HSSF.UserModel;
using NPOI.SS.Formula.Functions;
using NPOI.SS.UserModel;
using NPOI.SS.Util;
using NPOI.XSSF.UserModel;
using MedicalReimbursement.Models;
using MedicalReimbursement.Resources;
using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection.Metadata;
using static DevExpress.Data.Helpers.ExpressiveSortInfo;

namespace MedicalReimbursement.Helpers
{
    public static class ExcelHelper
    {
        private static string GetValueAsString(this ICell cell)
        {
            cell.SetCellType(CellType.String);
            return cell.StringCellValue;
        }

        private static int GetValueAsInteger(this ICell cell)
        {
            cell.SetCellType(CellType.Numeric);
            return cell.NumericCellValue.ToInteger();
        }

        private static decimal GetValueAsDecimal(this ICell cell)
        {
            switch (cell.CellType)
            {
                case CellType.Numeric:
                    // Jika cell adalah Numeric (termasuk format General yang berisi angka 0.8)
                    return (decimal)cell.NumericCellValue;

                case CellType.String:
                    // Jika cell ternyata tersimpan sebagai String (misal: user tidak sengaja memformat sebagai Text)
                    string stringValue = cell.StringCellValue?.Trim();
                    if (decimal.TryParse(stringValue, NumberStyles.Any, CultureInfo.InvariantCulture, out decimal result))
                    {
                        return result;
                    }
                    return 0;
                
                case CellType.Blank:
                    return 0;

                default:
                    return 0;
            }
        }

        private static bool GetValueAsBoolean(this ICell cell)
        {
            cell.SetCellType(CellType.Boolean);
            return cell.BooleanCellValue;
        }

        private static DateTime GetValueAsDateTime(this ICell cell)
        {
            return (DateTime)cell.DateCellValue;
        }

        private static DateTime? GetValueAsNullableDateTime(this ICell cell)
        {
            try
            {
                var date = cell.DateCellValue;
                if (date != default)
                    return date;
                else return null;
            }
            catch
            {
                return null;
            }
        }

        public static List<T> Import<T>(string filePath) where T : new()
        {
            XSSFWorkbook xssfwb;
            using (var stream = new FileStream(filePath, FileMode.Open, FileAccess.Read))
            {
                xssfwb = new XSSFWorkbook(stream);
            }

            var sheet = xssfwb.GetSheetAt(0);

            var rowHeader = sheet.GetRow(0);
            var colIndexList = new Dictionary<string, int>();
            foreach (var cell in rowHeader.Cells)
            {
                var colName = GetColumnName(cell.StringCellValue);
                colIndexList.Add(colName, cell.ColumnIndex);
            }

            var listResult = new List<T>();
            var currentRow = 1;
            while (currentRow <= sheet.LastRowNum)
            {
                var row = sheet.GetRow(currentRow);
                if (row == null) break;
                var obj = new T();

                foreach (var property in typeof(T).GetProperties())
                {
                    /*if (property.Name == "Price")
					{
						Console.WriteLine(property);
					}*/
                    var colName = GetColumnName(property.Name);
                    if (!colIndexList.ContainsKey(colName)) continue;

                    var colIndex = colIndexList[colName];
                    var cell = row.GetCell(colIndex);

                    if (cell == null)
                        property.SetValue(obj, null);
                    else if (property.PropertyType == typeof(string))
                        property.SetValue(obj, cell.GetValueAsString());
                    else if (property.PropertyType == typeof(int))
                        property.SetValue(obj, cell.GetValueAsInteger());
                    else if (property.PropertyType == typeof(int?))
                        property.SetValue(obj, cell.GetValueAsInteger());
                    else if (property.PropertyType == typeof(decimal))
                        property.SetValue(obj, cell.GetValueAsDecimal());
                    else if (property.PropertyType == typeof(decimal?))
                        property.SetValue(obj, cell.GetValueAsDecimal());
                    else if (property.PropertyType == typeof(DateTime))
                    {
                        if (cell.CellType == CellType.Numeric && DateUtil.IsCellDateFormatted(cell))
                            property.SetValue(obj, cell.GetValueAsDateTime());
                        else
                        {
                            // Try parse from string
                            var dateString = cell.GetValueAsString();
                            if (DateTime.TryParse(dateString, out var parsedDate))
                                property.SetValue(obj, parsedDate);
                        }
                    }
                    else if (property.PropertyType == typeof(DateTime?))
                    {
                        if (cell.CellType == CellType.Numeric && DateUtil.IsCellDateFormatted(cell))
                            property.SetValue(obj, cell.GetValueAsNullableDateTime());
                        else
                        {
                            // Try parse from string
                            var dateString = cell.GetValueAsString();
                            if (DateTime.TryParse(dateString, out var parsedDate))
                                property.SetValue(obj, parsedDate);
                            else
                                property.SetValue(obj, null);
                        }
                    }
                    else if (property.PropertyType == typeof(bool))
                        property.SetValue(obj, cell.GetValueAsBoolean());
                    else if (property.PropertyType == typeof(bool?))
                        property.SetValue(obj, cell.GetValueAsBoolean());
                    else if (property.PropertyType == typeof(Guid))
                        property.SetValue(obj, cell.GetValueAsString().ToGuid().GetValueOrDefault());
                    else if (property.PropertyType == typeof(Guid?))
                        property.SetValue(obj, cell.GetValueAsString().ToGuid());
                    else
                        property.SetValue(obj, Convert.ChangeType(cell.GetValueAsString(), property.PropertyType));
                }

                listResult.Add(obj);
                currentRow++;
            }

            return listResult;
        }

        private static string GetColumnName(string value)
        {
            return value.Replace(" ", "").ToLower();
        }

        public static byte[] CreateTemplateFile<T>()
        {
            var workbook = new XSSFWorkbook();
            var sheet = workbook.CreateSheet("Sheet1");
            var row = sheet.CreateRow(0);

            var properties = typeof(T).GetProperties()
                                                                .Where(x => !x.GetCustomAttributes(true).Any(x => x.GetType().Name == "NotExportAttribute"));

            var font = workbook.CreateFont();
            font.IsBold = true;
            var style = workbook.CreateCellStyle();
            style.SetFont(font);
            //style.BorderBottom=BorderStyle.Thin

            var colIndex = 0;
            foreach (var property in properties)
            {
                var cell = row.CreateCell(colIndex);
                cell.SetCellValue(property.Name);
                cell.CellStyle = style;
                colIndex++;
            }

            var stream = new MemoryStream();
            workbook.Write(stream);
            var content = stream.ToArray();

            return content;
        }

        public static byte[] CreateFile<T>(List<T> source)
        {
            var workbook = new XSSFWorkbook();
            var sheet = workbook.CreateSheet("Sheet1");
            var rowHeader = sheet.CreateRow(0);

            var properties = typeof(T).GetProperties()
                                                                .Where(x => !x.GetCustomAttributes(true).Any(x => x.GetType().Name == "NotExportAttribute"));

            //header
            var font = workbook.CreateFont();
            font.IsBold = true;
            var style = workbook.CreateCellStyle();
            style.SetFont(font);

            var colIndex = 0;
            foreach (var property in properties)
            {
                var cell = rowHeader.CreateCell(colIndex);
                cell.SetCellValue(property.Name);
                cell.CellStyle = style;
                colIndex++;
            }
            //end header


            //content
            var rowNum = 1;
            foreach (var item in source)
            {
                var rowContent = sheet.CreateRow(rowNum);

                var colContentIndex = 0;
                foreach (var property in properties)
                {
                    var cellContent = rowContent.CreateCell(colContentIndex);
                    var value = property.GetValue(item, null);

                    if (value == null)
                    {
                        cellContent.SetCellValue("");
                    }
                    else if (property.PropertyType == typeof(string))
                    {
                        cellContent.SetCellValue(value.ToString());
                    }
                    else if (property.PropertyType == typeof(int) || property.PropertyType == typeof(int?))
                    {
                        cellContent.SetCellValue(value.ToInteger());
                    }
                    else if (property.PropertyType == typeof(decimal) || property.PropertyType == typeof(decimal?))
                    {
                        cellContent.SetCellValue((double)value.ToDecimal());
                    }
                    else if (property.PropertyType == typeof(DateTime) || property.PropertyType == typeof(DateTime?))
                    {
                        var dateValue = (DateTime)value;
                        cellContent.SetCellValue(dateValue.ToString("yyyy-MM-dd"));
                    }
                    else cellContent.SetCellValue(value.ToString());

                    colContentIndex++;
                }

                rowNum++;
            }

            //end content


            var stream = new MemoryStream();
            workbook.Write(stream);
            var content = stream.ToArray();

            return content;
        }
        public static byte[] CreateFileV1<T>(List<T> source)
        {

            var workbook = new XSSFWorkbook();
            var sheet = new XSSFSheet();

            var properties = typeof(T).GetProperties()
                                                                .Where(x => !x.GetCustomAttributes(true).Any(x => x.GetType().Name == "NotExportAttribute"));


            //content
            var rowNum = 1;

            int selectedSheet = 1;
            foreach (var item in source)
            {
                if (rowNum > 1048575)
                {
                    rowNum = 1;
                    selectedSheet++;
                }
                if (rowNum == 1)
                {
                    sheet = (XSSFSheet)workbook.CreateSheet(selectedSheet.ToString());
                    var rowHeader = sheet.CreateRow(0);


                    //header
                    var font = workbook.CreateFont();
                    font.IsBold = true;
                    var style = workbook.CreateCellStyle();
                    style.SetFont(font);

                    var colIndex = 0;
                    foreach (var property in properties)
                    {
                        var cell = rowHeader.CreateCell(colIndex);
                        cell.SetCellValue(property.Name);
                        cell.CellStyle = style;
                        colIndex++;
                    }
                    //end header
                }

                var rowContent = sheet.CreateRow(rowNum);

                var colContentIndex = 0;
                foreach (var property in properties)
                {
                    var cellContent = rowContent.CreateCell(colContentIndex);
                    var value = property.GetValue(item, null);

                    if (value == null)
                    {
                        cellContent.SetCellValue("");
                    }
                    else if (property.PropertyType == typeof(string))
                    {
                        cellContent.SetCellValue(value.ToString());
                    }
                    else if (property.PropertyType == typeof(int) || property.PropertyType == typeof(int?))
                    {
                        cellContent.SetCellValue(value.ToInteger());
                    }
                    else if (property.PropertyType == typeof(decimal) || property.PropertyType == typeof(decimal?))
                    {
                        cellContent.SetCellValue((double)value.ToDecimal());
                    }
                    else if (property.PropertyType == typeof(DateTime) || property.PropertyType == typeof(DateTime?))
                    {
                        var dateValue = (DateTime)value;
                        cellContent.SetCellValue(dateValue.ToString("yyyy-MM-dd"));
                    }
                    else cellContent.SetCellValue(value.ToString());

                    colContentIndex++;
                }

                rowNum++;
            }

            //end content


            var stream = new MemoryStream();
            workbook.Write(stream);
            var content = stream.ToArray();

            return content;
        }

}
}
