// Author: Anushka
// Date: 2026-12-03
// Purpose: Strongly typed ViewModel for Library OPAC, Circulation, Reservations, and Fines workspace.

using System.Collections.Generic;
using CMS.Models.Library;

namespace CMS.Web.Areas.Library.Models
{
    public sealed class LibraryWorkspaceViewModel
    {
        public string ActiveTab { get; set; } = "opac";
        public string SearchTerm { get; set; } = string.Empty;
        public string StatusMessage { get; set; } = string.Empty;
        public string ErrorMessage { get; set; } = string.Empty;
        public bool ApiConnected { get; set; }
        public bool CanManageLibrary { get; set; }
        public List<BookCatalogDto> Books { get; set; } = new List<BookCatalogDto>();
        public List<BookCopyDto> Copies { get; set; } = new List<BookCopyDto>();
        public List<BorrowingPolicyDto> Policies { get; set; } = new List<BorrowingPolicyDto>();
        public List<LibraryMemberDto> Members { get; set; } = new List<LibraryMemberDto>();
        public List<BookLoanDto> Loans { get; set; } = new List<BookLoanDto>();
        public List<BookReservationDto> Reservations { get; set; } = new List<BookReservationDto>();
        public List<LibraryFineDto> Fines { get; set; } = new List<LibraryFineDto>();
    }
}
