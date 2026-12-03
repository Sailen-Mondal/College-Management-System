// Author: Anushka
// Date: 2026-12-03
// Purpose: FluentValidation rules for Communication Outbox, Templates, Notices, In-App Notifications, Events, and Helpdesk API requests (FR-COM-01..04).

using CMS.Models.Common;
using CMS.Models.Communication;
using FluentValidation;

namespace CMS.Api.Controllers.Communication
{
    public sealed class UpsertNotificationTemplateValidator : AbstractValidator<UpsertNotificationTemplateRequest>
    {
        public UpsertNotificationTemplateValidator()
        {
            RuleFor(x => x.TemplateCode).NotEmpty().MaximumLength(64);
            RuleFor(x => x.TemplateName).NotEmpty().MaximumLength(150);
            RuleFor(x => x.Channel)
                .NotEmpty()
                .Must(c => NotificationChannels.All.Contains(c, StringComparer.OrdinalIgnoreCase))
                .WithMessage("Channel must be EMAIL, SMS, or INAPP.");
            RuleFor(x => x.SubjectTemplate).MaximumLength(256);
            RuleFor(x => x.BodyTemplate).NotEmpty();
            RuleFor(x => x.DltTemplateId).MaximumLength(64);
        }
    }

    public sealed class EnqueueTemplatedNotificationValidator : AbstractValidator<EnqueueTemplatedNotificationRequest>
    {
        public EnqueueTemplatedNotificationValidator()
        {
            RuleFor(x => x.TemplateCode).NotEmpty().MaximumLength(64);
            RuleFor(x => x.Recipient).NotEmpty().MaximumLength(256);
        }
    }

    public sealed class EnqueueRawNotificationValidator : AbstractValidator<EnqueueRawNotificationRequest>
    {
        public EnqueueRawNotificationValidator()
        {
            RuleFor(x => x.JobType).NotEmpty().MaximumLength(64);
            RuleFor(x => x.Channel)
                .NotEmpty()
                .Must(c => NotificationChannels.All.Contains(c, StringComparer.OrdinalIgnoreCase))
                .WithMessage("Channel must be EMAIL, SMS, or INAPP.");
            RuleFor(x => x.Recipient).NotEmpty().MaximumLength(256);
            RuleFor(x => x.Subject).MaximumLength(256);
            RuleFor(x => x.Body).NotEmpty();
        }
    }

    public sealed class UpsertNoticeValidator : AbstractValidator<UpsertNoticeRequest>
    {
        public UpsertNoticeValidator()
        {
            RuleFor(x => x.NoticeNumber).MaximumLength(40);
            RuleFor(x => x.Title).NotEmpty().MaximumLength(200);
            RuleFor(x => x.Category)
                .NotEmpty()
                .Must(c => NoticeCategories.All.Contains(c, StringComparer.OrdinalIgnoreCase))
                .WithMessage("Category must be Academic, Examination, Fee, Event, Holiday, General, or Urgent.");
            RuleFor(x => x.Priority)
                .NotEmpty()
                .Must(p => NoticePriorities.All.Contains(p, StringComparer.OrdinalIgnoreCase))
                .WithMessage("Priority must be Normal, Important, or Urgent.");
            RuleFor(x => x.Status)
                .NotEmpty()
                .Must(s => NoticeStatuses.All.Contains(s, StringComparer.OrdinalIgnoreCase))
                .WithMessage("Status must be Draft, Published, or Archived.");
            RuleFor(x => x.Summary).MaximumLength(400);
            RuleFor(x => x.Body).NotEmpty().MaximumLength(10000);
            RuleForEach(x => x.Targets).ChildRules(target =>
            {
                target.RuleFor(t => t.TargetRoleCode)
                    .Must(r => string.IsNullOrWhiteSpace(r)
                        || string.Equals(r.Trim(), "ALL", StringComparison.OrdinalIgnoreCase)
                        || SecurityConstants.Roles.All.Contains(r.Trim(), StringComparer.OrdinalIgnoreCase))
                    .WithMessage("TargetRoleCode must be ALL or a valid CMS role code.");
                target.RuleFor(t => t.BatchLabel).MaximumLength(64);
            });
        }
    }

    public sealed class UpdateNoticeStatusValidator : AbstractValidator<UpdateNoticeStatusRequest>
    {
        public UpdateNoticeStatusValidator()
        {
            RuleFor(x => x.NewStatus)
                .NotEmpty()
                .Must(s => NoticeStatuses.All.Contains(s, StringComparer.OrdinalIgnoreCase))
                .WithMessage("NewStatus must be Draft, Published, or Archived.");
        }
    }

    public sealed class CreateInAppNotificationValidator : AbstractValidator<CreateInAppNotificationRequest>
    {
        public CreateInAppNotificationValidator()
        {
            RuleFor(x => x.Title).NotEmpty().MaximumLength(200);
            RuleFor(x => x.Message).NotEmpty().MaximumLength(1000);
            RuleFor(x => x.Category)
                .NotEmpty()
                .Must(c => InAppNotificationCategories.All.Contains(c, StringComparer.OrdinalIgnoreCase))
                .WithMessage("Category must be Notice, Event, Helpdesk, Attendance, Exam, Fee, or System.");
            RuleFor(x => x.LinkUrl).MaximumLength(300);
            RuleFor(x => x.TargetRoleCode)
                .Must(r => string.IsNullOrWhiteSpace(r)
                    || string.Equals(r.Trim(), "ALL", StringComparison.OrdinalIgnoreCase)
                    || SecurityConstants.Roles.All.Contains(r.Trim(), StringComparer.OrdinalIgnoreCase))
                .WithMessage("TargetRoleCode must be ALL or a valid CMS role code.");
        }
    }

    public sealed class UpsertAcademicEventValidator : AbstractValidator<UpsertAcademicEventRequest>
    {
        public UpsertAcademicEventValidator()
        {
            RuleFor(x => x.Title).NotEmpty().MaximumLength(200);
            RuleFor(x => x.EventType)
                .NotEmpty()
                .Must(t => AcademicEventTypes.All.Contains(t, StringComparer.OrdinalIgnoreCase))
                .WithMessage("Unsupported AcademicEvent EventType.");
            RuleFor(x => x.Status)
                .NotEmpty()
                .Must(s => AcademicEventStatuses.All.Contains(s, StringComparer.OrdinalIgnoreCase))
                .WithMessage("Status must be Scheduled, Completed, or Cancelled.");
            RuleFor(x => x.Description).MaximumLength(2000);
            RuleFor(x => x.Venue).MaximumLength(150);
            RuleFor(x => x.EndDateTimeUtc)
                .GreaterThanOrEqualTo(x => x.StartDateTimeUtc)
                .WithMessage("EndDateTimeUtc must be on or after StartDateTimeUtc.");
            RuleFor(x => x.AudienceRoleCode)
                .Must(r => string.IsNullOrWhiteSpace(r)
                    || string.Equals(r.Trim(), "ALL", StringComparison.OrdinalIgnoreCase)
                    || SecurityConstants.Roles.All.Contains(r.Trim(), StringComparer.OrdinalIgnoreCase))
                .WithMessage("AudienceRoleCode must be ALL or a valid CMS role code.");
        }
    }

    public sealed class UpdateAcademicEventStatusValidator : AbstractValidator<UpdateAcademicEventStatusRequest>
    {
        public UpdateAcademicEventStatusValidator()
        {
            RuleFor(x => x.NewStatus)
                .NotEmpty()
                .Must(s => AcademicEventStatuses.All.Contains(s, StringComparer.OrdinalIgnoreCase))
                .WithMessage("NewStatus must be Scheduled, Completed, or Cancelled.");
        }
    }

    public sealed class CreateHelpdeskTicketValidator : AbstractValidator<CreateHelpdeskTicketRequest>
    {
        public CreateHelpdeskTicketValidator()
        {
            RuleFor(x => x.Category)
                .NotEmpty()
                .Must(c => HelpdeskCategories.All.Contains(c, StringComparer.OrdinalIgnoreCase))
                .WithMessage("Unsupported helpdesk Category.");
            RuleFor(x => x.Priority)
                .NotEmpty()
                .Must(p => HelpdeskPriorities.All.Contains(p, StringComparer.OrdinalIgnoreCase))
                .WithMessage("Priority must be Low, Medium, High, or Urgent.");
            RuleFor(x => x.Subject).NotEmpty().MaximumLength(200);
            RuleFor(x => x.Description).NotEmpty().MaximumLength(8000);
        }
    }

    public sealed class AddHelpdeskCommentValidator : AbstractValidator<AddHelpdeskCommentRequest>
    {
        public AddHelpdeskCommentValidator()
        {
            RuleFor(x => x.CommentText).NotEmpty().MaximumLength(2000);
        }
    }

    public sealed class UpdateHelpdeskTicketStatusValidator : AbstractValidator<UpdateHelpdeskTicketStatusRequest>
    {
        public UpdateHelpdeskTicketStatusValidator()
        {
            RuleFor(x => x.NewStatus)
                .NotEmpty()
                .Must(s => HelpdeskStatuses.All.Contains(s, StringComparer.OrdinalIgnoreCase))
                .WithMessage("NewStatus must be Open, InProgress, AwaitingInfo, Resolved, Closed, or Reopened.");
            RuleFor(x => x.AssignedToName).MaximumLength(150);
            RuleFor(x => x.ResolutionNotes).MaximumLength(1000);
        }
    }
}
