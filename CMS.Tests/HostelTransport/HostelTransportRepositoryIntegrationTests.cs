// Author: Anushka
// Date: 2026-12-03
// Purpose: LocalDB integration tests verifying seeded Hostel and Transport records, atomic capacity checks, and vacate restoration against CMS_Dev.

using CMS.DataAccess.Core;
using CMS.DataAccess.HostelTransport;
using CMS.DataAccess.MasterData;
using CMS.Models.HostelTransport;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Options;
using Xunit;

namespace CMS.Tests.HostelTransport
{
    public sealed class HostelTransportRepositoryIntegrationTests
    {
        private const string LocalDbConnectionString =
            "Server=(localdb)\\MSSQLLocalDB;Database=CMS_Dev;Trusted_Connection=True;TrustServerCertificate=True;Encrypt=True;";

        [Fact]
        public async Task SeededHostelTransportData_AndAtomicAllocateVacate_WorkEndToEnd()
        {
            var sqlHelper = new SqlHelper(Options.Create(new DatabaseOptions { DefaultConnection = LocalDbConnectionString }));
            var htRepo = new SqlHostelTransportRepository(sqlHelper);
            var mstRepo = new SqlMasterDataRepository(sqlHelper);

            var activeYear = (await mstRepo.ListAcademicYearsAsync()).First(y => y.YearCode == "2026-27");
            var hostels = await htRepo.ListHostelsAsync();
            Assert.Contains(hostels, h => h.HostelCode == "HST-VBH");
            Assert.Contains(hostels, h => h.HostelCode == "HST-SNH");

            var routes = await htRepo.ListTransportRoutesAsync();
            Assert.Contains(routes, r => r.RouteCode == "RT-SL-01");

            var boysHostel = hostels.First(h => h.HostelCode == "HST-VBH");
            var roomNum = "IT-" + Guid.NewGuid().ToString("N")[..6].ToUpperInvariant();
            long? roomId = null;
            long? alloc1 = null;

            try
            {
                roomId = await htRepo.UpsertHostelRoomAsync(new UpsertHostelRoomRequest
                {
                    HostelId = boysHostel.HostelId,
                    BlockName = "IT-Block",
                    RoomNumber = roomNum,
                    RoomType = "Single",
                    BedCapacity = 1
                });

                var okAlloc = await htRepo.AllocateHostelBedAsync(new AllocateHostelBedRequest
                {
                    RoomId = roomId.Value,
                    AcademicYearId = activeYear.AcademicYearId,
                    StudentId = 990111,
                    EnrolmentNo = "IT-STU-990111",
                    StudentName = "Test Resident 1"
                });
                Assert.Equal(0, okAlloc.ResultCode);
                alloc1 = okAlloc.AllocationId;

                var fullAlloc = await htRepo.AllocateHostelBedAsync(new AllocateHostelBedRequest
                {
                    RoomId = roomId.Value,
                    AcademicYearId = activeYear.AcademicYearId,
                    StudentId = 990112,
                    EnrolmentNo = "IT-STU-990112",
                    StudentName = "Test Resident 2"
                });
                Assert.Equal(-2, fullAlloc.ResultCode);

                var vacated = await htRepo.VacateHostelBedAsync(alloc1!.Value);
                Assert.Equal(1, vacated);
            }
            finally
            {
                await using var conn = new SqlConnection(LocalDbConnectionString);
                await conn.OpenAsync();
                await using var cmd = new SqlCommand(
                    @"DELETE FROM [ht].[HostelAllocations] WHERE [AllocationId] = @AllocId;
                      DELETE FROM [ht].[HostelRooms] WHERE [RoomId] = @RoomId;", conn);
                cmd.Parameters.AddWithValue("@AllocId", (object?)alloc1 ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@RoomId", (object?)roomId ?? DBNull.Value);
                await cmd.ExecuteNonQueryAsync();
            }
        }
    }
}
