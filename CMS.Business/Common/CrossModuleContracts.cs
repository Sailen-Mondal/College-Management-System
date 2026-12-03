// Author: Anushka
// Date: 2026-12-03
// Purpose: Cross-module DI contracts for Admissions->SIS enrolment and Exams/Library/HT->Fees integration.

using CMS.Models.Common;

namespace CMS.Business.Common
{
    public interface IStudentEnrolmentService
    {
        Task<StudentEnrolmentContractResult> CreateOrGetFromAdmissionAsync(
            StudentEnrolmentContractRequest request,
            CancellationToken cancellationToken = default);
    }

    public interface IFeeDuesGateway
    {
        Task<FeeDuesEligibilityResult> CheckStudentEligibilityAsync(
            long studentId,
            long? academicYearId = null,
            CancellationToken cancellationToken = default);
    }

    public interface IFeeDemandIssuer
    {
        Task<ServiceFeeDemandResult> CreateDemandFromServiceAsync(
            ServiceFeeDemandRequest request,
            CancellationToken cancellationToken = default);
    }
}
