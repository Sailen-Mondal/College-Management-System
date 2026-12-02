// Author: Anushka
// Date: 2026-12-02
// Purpose: Implements ClosedXML bulk Excel template generation, row-level validation import, and sanitized export (FR-MST-05).

using System.Globalization;
using ClosedXML.Excel;
using CMS.Business.Common;
using CMS.DataAccess.MasterData;
using CMS.Models.MasterData;

namespace CMS.Business.MasterData
{
    public sealed class MasterBulkImportService : IMasterBulkImportService
    {
        private readonly IMasterDataRepository _repository;
        private readonly IMasterDataService _masterDataService;
        private readonly IExcelExporter _excelExporter;

        public MasterBulkImportService(
            IMasterDataRepository repository,
            IMasterDataService masterDataService,
            IExcelExporter excelExporter)
        {
            ArgumentNullException.ThrowIfNull(repository);
            ArgumentNullException.ThrowIfNull(masterDataService);
            ArgumentNullException.ThrowIfNull(excelExporter);

            _repository = repository;
            _masterDataService = masterDataService;
            _excelExporter = excelExporter;
        }

        public byte[] GenerateTemplate(string entityType)
        {
            var normalized = NormalizeEntityType(entityType);

            return normalized switch
            {
                "departments" => _excelExporter.Export(new ExcelExportRequest
                {
                    SheetName = "Departments",
                    Title = "Department Bulk Import Template",
                    Headers = new[] { "DepartmentCode", "DepartmentName", "ShortName", "IsAcademic", "IsActive" },
                    Rows = new IReadOnlyList<object?>[]
                    {
                        new object?[] { "IT", "Information Technology", "IT", "true", "true" }
                    }
                }),
                "programs" => _excelExporter.Export(new ExcelExportRequest
                {
                    SheetName = "Programs",
                    Title = "Program Bulk Import Template",
                    Headers = new[] { "DepartmentCode", "ProgramCode", "ProgramName", "DegreeLevel", "DurationYears", "TotalSemesters", "IntakeCapacity", "IsActive" },
                    Rows = new IReadOnlyList<object?>[]
                    {
                        new object?[] { "CSE", "MTECH-CSE", "M.Tech in Computer Science", "PG", 2, 4, 30, "true" }
                    }
                }),
                "courses" => _excelExporter.Export(new ExcelExportRequest
                {
                    SheetName = "Courses",
                    Title = "Course Bulk Import Template",
                    Headers = new[] { "DepartmentCode", "ProgramCode", "CourseCode", "CourseTitle", "CourseType", "SemesterNumber", "Credits", "MaxInternalMarks", "MaxExternalMarks", "IsActive" },
                    Rows = new IReadOnlyList<object?>[]
                    {
                        new object?[] { "CSE", "BTECH-CSE", "CS301", "Operating Systems", "Theory", 3, 4.0, 40, 60, "true" }
                    }
                }),
                "fee-heads" => _excelExporter.Export(new ExcelExportRequest
                {
                    SheetName = "FeeHeads",
                    Title = "Fee Head Bulk Import Template",
                    Headers = new[] { "FeeHeadCode", "FeeHeadName", "Category", "IsRefundable", "IsActive" },
                    Rows = new IReadOnlyList<object?>[]
                    {
                        new object?[] { "DEVELOPMENT", "Annual Development Fee", "Misc", "false", "true" }
                    }
                }),
                "holidays" => _excelExporter.Export(new ExcelExportRequest
                {
                    SheetName = "Holidays",
                    Title = "Holiday Calendar Bulk Import Template",
                    Headers = new[] { "YearCode", "HolidayDate", "HolidayName", "HolidayType", "IsActive" },
                    Rows = new IReadOnlyList<object?>[]
                    {
                        new object?[] { "2026-27", "2026-11-08", "Diwali Holiday", "National", "true" }
                    }
                }),
                _ => throw new ArgumentException($"Unsupported bulk import entity '{entityType}'.", nameof(entityType))
            };
        }

        public async Task<MasterBulkImportResultDto> ImportAsync(
            string entityType,
            Stream xlsxStream,
            CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(xlsxStream);
            var normalized = NormalizeEntityType(entityType);

            using var buffer = new MemoryStream();
            await xlsxStream.CopyToAsync(buffer, cancellationToken).ConfigureAwait(false);
            if (buffer.Length < 4)
            {
                throw new ArgumentException("Uploaded file is empty or invalid.", nameof(xlsxStream));
            }

            var raw = buffer.ToArray();
            // Verify ZIP/OOXML magic bytes (PK) rather than trusting file extension alone.
            if (raw[0] != 0x50 || raw[1] != 0x4B)
            {
                throw new ArgumentException("Only valid .xlsx OpenXML workbooks are accepted.", nameof(xlsxStream));
            }

            buffer.Position = 0;
            using var workbook = new XLWorkbook(buffer);
            var worksheet = workbook.Worksheets.FirstOrDefault()
                ?? throw new ArgumentException("Workbook does not contain any worksheet.", nameof(xlsxStream));

            var headerRow = FindHeaderRow(worksheet);
            if (headerRow == null)
            {
                throw new ArgumentException("Could not locate column header row in worksheet.", nameof(xlsxStream));
            }

            var colMap = BuildColumnMap(headerRow);
            var lastRow = worksheet.LastRowUsed()?.RowNumber() ?? headerRow.RowNumber();

            var result = new MasterBulkImportResultDto { EntityType = normalized };
            var startRow = headerRow.RowNumber() + 1;

            IReadOnlyDictionary<string, long>? deptMap = null;
            IReadOnlyDictionary<string, long>? progMap = null;
            IReadOnlyDictionary<string, long>? yearMap = null;

            if (normalized is "programs" or "courses")
            {
                var depts = await _repository.ListDepartmentsAsync(null, null, cancellationToken).ConfigureAwait(false);
                deptMap = depts.ToDictionary(d => d.DepartmentCode, d => d.DepartmentId, StringComparer.OrdinalIgnoreCase);
            }

            if (normalized == "courses")
            {
                var progs = await _repository.ListProgramsAsync(null, null, null, null, cancellationToken).ConfigureAwait(false);
                progMap = progs.ToDictionary(p => p.ProgramCode, p => p.ProgramId, StringComparer.OrdinalIgnoreCase);
            }

            if (normalized == "holidays")
            {
                var years = await _repository.ListAcademicYearsAsync(null, cancellationToken).ConfigureAwait(false);
                yearMap = years.ToDictionary(y => y.YearCode, y => y.AcademicYearId, StringComparer.OrdinalIgnoreCase);
            }

            for (var r = startRow; r <= lastRow; r++)
            {
                var row = worksheet.Row(r);
                if (row.IsEmpty())
                {
                    continue;
                }

                result.TotalRows++;
                var identifier = string.Empty;

                try
                {
                    switch (normalized)
                    {
                        case "departments":
                            identifier = ReadCell(row, colMap, "DepartmentCode");
                            await _masterDataService.UpsertDepartmentAsync(new UpsertDepartmentRequest
                            {
                                DepartmentCode = identifier,
                                DepartmentName = ReadCell(row, colMap, "DepartmentName"),
                                ShortName = ReadCell(row, colMap, "ShortName"),
                                IsAcademic = ReadBool(row, colMap, "IsAcademic", true),
                                IsActive = ReadBool(row, colMap, "IsActive", true)
                            }, cancellationToken).ConfigureAwait(false);
                            break;

                        case "programs":
                            var deptCode = ReadCell(row, colMap, "DepartmentCode");
                            identifier = ReadCell(row, colMap, "ProgramCode");
                            if (!deptMap!.TryGetValue(deptCode, out var deptId))
                            {
                                throw new ArgumentException($"Unknown DepartmentCode '{deptCode}'.");
                            }

                            await _masterDataService.UpsertProgramAsync(new UpsertProgramRequest
                            {
                                DepartmentId = deptId,
                                ProgramCode = identifier,
                                ProgramName = ReadCell(row, colMap, "ProgramName"),
                                DegreeLevel = ReadCell(row, colMap, "DegreeLevel"),
                                DurationYears = ReadInt(row, colMap, "DurationYears"),
                                TotalSemesters = ReadInt(row, colMap, "TotalSemesters"),
                                IntakeCapacity = ReadInt(row, colMap, "IntakeCapacity", 60),
                                IsActive = ReadBool(row, colMap, "IsActive", true)
                            }, cancellationToken).ConfigureAwait(false);
                            break;

                        case "courses":
                            var cDeptCode = ReadCell(row, colMap, "DepartmentCode");
                            var cProgCode = ReadCell(row, colMap, "ProgramCode");
                            identifier = ReadCell(row, colMap, "CourseCode");
                            if (!deptMap!.TryGetValue(cDeptCode, out var cDeptId))
                            {
                                throw new ArgumentException($"Unknown DepartmentCode '{cDeptCode}'.");
                            }

                            long? cProgId = null;
                            if (!string.IsNullOrWhiteSpace(cProgCode))
                            {
                                if (!progMap!.TryGetValue(cProgCode, out var resolvedProgId))
                                {
                                    throw new ArgumentException($"Unknown ProgramCode '{cProgCode}'.");
                                }
                                cProgId = resolvedProgId;
                            }

                            await _masterDataService.UpsertCourseAsync(new UpsertCourseRequest
                            {
                                DepartmentId = cDeptId,
                                ProgramId = cProgId,
                                CourseCode = identifier,
                                CourseTitle = ReadCell(row, colMap, "CourseTitle"),
                                CourseType = ReadCell(row, colMap, "CourseType"),
                                SemesterNumber = ReadInt(row, colMap, "SemesterNumber"),
                                Credits = ReadDecimal(row, colMap, "Credits"),
                                MaxInternalMarks = ReadInt(row, colMap, "MaxInternalMarks", 40),
                                MaxExternalMarks = ReadInt(row, colMap, "MaxExternalMarks", 60),
                                IsActive = ReadBool(row, colMap, "IsActive", true)
                            }, cancellationToken).ConfigureAwait(false);
                            break;

                        case "fee-heads":
                            identifier = ReadCell(row, colMap, "FeeHeadCode");
                            await _masterDataService.UpsertFeeHeadAsync(new UpsertFeeHeadRequest
                            {
                                FeeHeadCode = identifier,
                                FeeHeadName = ReadCell(row, colMap, "FeeHeadName"),
                                Category = ReadCell(row, colMap, "Category"),
                                IsRefundable = ReadBool(row, colMap, "IsRefundable", false),
                                IsActive = ReadBool(row, colMap, "IsActive", true)
                            }, cancellationToken).ConfigureAwait(false);
                            break;

                        case "holidays":
                            var yearCode = ReadCell(row, colMap, "YearCode");
                            var dateText = ReadCell(row, colMap, "HolidayDate");
                            identifier = $"{yearCode}/{dateText}";
                            if (!yearMap!.TryGetValue(yearCode, out var ayId))
                            {
                                throw new ArgumentException($"Unknown YearCode '{yearCode}'.");
                            }

                            if (!DateTime.TryParse(dateText, CultureInfo.InvariantCulture, DateTimeStyles.None, out var holidayDate))
                            {
                                throw new ArgumentException($"Invalid HolidayDate '{dateText}'. Expected yyyy-MM-dd.");
                            }

                            await _masterDataService.UpsertHolidayAsync(new UpsertHolidayRequest
                            {
                                AcademicYearId = ayId,
                                HolidayDate = holidayDate.Date,
                                HolidayName = ReadCell(row, colMap, "HolidayName"),
                                HolidayType = ReadCell(row, colMap, "HolidayType"),
                                IsActive = ReadBool(row, colMap, "IsActive", true)
                            }, cancellationToken).ConfigureAwait(false);
                            break;
                    }

                    result.ImportedCount++;
                }
                catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or FormatException)
                {
                    result.ErrorCount++;
                    result.Errors.Add(new MasterBulkImportRowErrorDto
                    {
                        RowNumber = r,
                        Identifier = identifier,
                        Message = ex.Message
                    });
                }
            }

            return result;
        }

        public async Task<byte[]> ExportAsync(string entityType, CancellationToken cancellationToken = default)
        {
            var normalized = NormalizeEntityType(entityType);

            switch (normalized)
            {
                case "departments":
                    var depts = await _repository.ListDepartmentsAsync(null, null, cancellationToken).ConfigureAwait(false);
                    return _excelExporter.Export(new ExcelExportRequest
                    {
                        SheetName = "Departments",
                        Title = "Departments Master Export",
                        Headers = new[] { "DepartmentCode", "DepartmentName", "ShortName", "IsAcademic", "IsActive" },
                        Rows = depts.Select(d => (IReadOnlyList<object?>)new object?[]
                        {
                            d.DepartmentCode, d.DepartmentName, d.ShortName, d.IsAcademic, d.IsActive
                        }).ToList()
                    });

                case "programs":
                    var progs = await _repository.ListProgramsAsync(null, null, null, null, cancellationToken).ConfigureAwait(false);
                    return _excelExporter.Export(new ExcelExportRequest
                    {
                        SheetName = "Programs",
                        Title = "Programs Master Export",
                        Headers = new[] { "DepartmentCode", "ProgramCode", "ProgramName", "DegreeLevel", "DurationYears", "TotalSemesters", "IntakeCapacity", "IsActive" },
                        Rows = progs.Select(p => (IReadOnlyList<object?>)new object?[]
                        {
                            p.DepartmentCode, p.ProgramCode, p.ProgramName, p.DegreeLevel, p.DurationYears, p.TotalSemesters, p.IntakeCapacity, p.IsActive
                        }).ToList()
                    });

                case "courses":
                    var courses = await _repository.ListCoursesAsync(null, null, null, null, null, cancellationToken).ConfigureAwait(false);
                    return _excelExporter.Export(new ExcelExportRequest
                    {
                        SheetName = "Courses",
                        Title = "Courses Master Export",
                        Headers = new[] { "DepartmentCode", "ProgramCode", "CourseCode", "CourseTitle", "CourseType", "SemesterNumber", "Credits", "MaxInternalMarks", "MaxExternalMarks", "IsActive" },
                        Rows = courses.Select(c => (IReadOnlyList<object?>)new object?[]
                        {
                            c.DepartmentCode, c.ProgramCode, c.CourseCode, c.CourseTitle, c.CourseType, c.SemesterNumber, c.Credits, c.MaxInternalMarks, c.MaxExternalMarks, c.IsActive
                        }).ToList()
                    });

                case "fee-heads":
                    var heads = await _repository.ListFeeHeadsAsync(null, null, cancellationToken).ConfigureAwait(false);
                    return _excelExporter.Export(new ExcelExportRequest
                    {
                        SheetName = "FeeHeads",
                        Title = "Fee Heads Master Export",
                        Headers = new[] { "FeeHeadCode", "FeeHeadName", "Category", "IsRefundable", "IsActive" },
                        Rows = heads.Select(f => (IReadOnlyList<object?>)new object?[]
                        {
                            f.FeeHeadCode, f.FeeHeadName, f.Category, f.IsRefundable, f.IsActive
                        }).ToList()
                    });

                case "holidays":
                    var holidays = await _repository.ListHolidaysAsync(null, null, cancellationToken).ConfigureAwait(false);
                    return _excelExporter.Export(new ExcelExportRequest
                    {
                        SheetName = "Holidays",
                        Title = "Holiday Calendar Export",
                        Headers = new[] { "YearCode", "HolidayDate", "HolidayName", "HolidayType", "IsActive" },
                        Rows = holidays.Select(h => (IReadOnlyList<object?>)new object?[]
                        {
                            h.YearCode, h.HolidayDate.ToString("dd-MMM-yyyy", CultureInfo.InvariantCulture), h.HolidayName, h.HolidayType, h.IsActive
                        }).ToList()
                    });

                default:
                    throw new ArgumentException($"Unsupported export entity '{entityType}'.", nameof(entityType));
            }
        }

        private static string NormalizeEntityType(string entityType)
        {
            if (string.IsNullOrWhiteSpace(entityType))
            {
                throw new ArgumentException("EntityType is required.", nameof(entityType));
            }

            var normalized = entityType.Trim().ToLowerInvariant();
            if (!MasterEntityConstants.BulkImportEntities.Contains(normalized))
            {
                throw new ArgumentException($"Unsupported entityType '{entityType}'. Allowed: {string.Join(", ", MasterEntityConstants.BulkImportEntities)}.", nameof(entityType));
            }

            return normalized;
        }

        private static IXLRow? FindHeaderRow(IXLWorksheet worksheet)
        {
            // Support both direct row-1 tables and ClosedXML-exported sheets whose row 1 is a banner title.
            var knownFirstColumns = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                "DepartmentCode", "FeeHeadCode", "YearCode"
            };

            foreach (var row in worksheet.RowsUsed().Take(5))
            {
                var firstCell = row.Cell(1).GetString().Trim();
                if (knownFirstColumns.Contains(firstCell))
                {
                    return row;
                }
            }

            return worksheet.FirstRowUsed();
        }

        private static Dictionary<string, int> BuildColumnMap(IXLRow headerRow)
        {
            var map = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            foreach (var cell in headerRow.CellsUsed())
            {
                var name = cell.GetString().Trim();
                if (!string.IsNullOrWhiteSpace(name))
                {
                    map[name] = cell.Address.ColumnNumber;
                }
            }

            return map;
        }

        private static string ReadCell(IXLRow row, IReadOnlyDictionary<string, int> colMap, string columnName)
        {
            if (!colMap.TryGetValue(columnName, out var col))
            {
                return string.Empty;
            }

            var cell = row.Cell(col);
            if (cell.DataType == XLDataType.DateTime)
            {
                return cell.GetDateTime().ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            }

            return cell.GetFormattedString().Trim();
        }

        private static int ReadInt(IXLRow row, IReadOnlyDictionary<string, int> colMap, string columnName, int? defaultValue = null)
        {
            var text = ReadCell(row, colMap, columnName);
            if (string.IsNullOrWhiteSpace(text) && defaultValue.HasValue)
            {
                return defaultValue.Value;
            }

            return int.Parse(text, CultureInfo.InvariantCulture);
        }

        private static decimal ReadDecimal(IXLRow row, IReadOnlyDictionary<string, int> colMap, string columnName)
        {
            var text = ReadCell(row, colMap, columnName);
            return decimal.Parse(text, CultureInfo.InvariantCulture);
        }

        private static bool ReadBool(IXLRow row, IReadOnlyDictionary<string, int> colMap, string columnName, bool defaultValue)
        {
            var text = ReadCell(row, colMap, columnName);
            if (string.IsNullOrWhiteSpace(text))
            {
                return defaultValue;
            }

            if (text == "1" || text.Equals("yes", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            if (text == "0" || text.Equals("no", StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            return bool.Parse(text);
        }
    }
}
