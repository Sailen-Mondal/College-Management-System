// Author: Anushka
// Date: 2026-12-03
// Purpose: ViewModel for Module 04 Students directory, Student 360, promotion, and PDF certificates.

using System.Collections.Generic;
using CMS.Models.Exams;
using CMS.Models.MasterData;
using CMS.Models.Portal;
using CMS.Models.Students;

namespace CMS.Web.Areas.Students.Models
{
    public sealed class StudentsWorkspaceViewModel
    {
        public string ActiveTab { get; set; } = "directory";
        public string SearchTerm { get; set; } = string.Empty;
        public long? FilterProgramId { get; set; }
        public long? FilterAcademicYearId { get; set; }
        public int? FilterSemesterNumber { get; set; }
        public string FilterStatus { get; set; } = string.Empty;
        public long? SelectedStudentId { get; set; }
        public string StatusMessage { get; set; } = string.Empty;
        public string ErrorMessage { get; set; } = string.Empty;
        public bool ApiConnected { get; set; }
        public List<AcademicYearDto> AcademicYears { get; set; } = new List<AcademicYearDto>();
        public List<ProgramDto> Programs { get; set; } = new List<ProgramDto>();
        public List<SectionDto> Sections { get; set; } = new List<SectionDto>();
        public List<StudentProfileDto> Students { get; set; } = new List<StudentProfileDto>();
        public Student360Dto SelectedStudent360 { get; set; }
        public List<StudentSemesterResultDto> ExamResults { get; set; } = new List<StudentSemesterResultDto>();
        public List<CertificateRecordDto> Certificates { get; set; } = new List<CertificateRecordDto>();
        public List<ProfileUpdateRequestDto> ProfileRequests { get; set; } = new List<ProfileUpdateRequestDto>();
    }
}
