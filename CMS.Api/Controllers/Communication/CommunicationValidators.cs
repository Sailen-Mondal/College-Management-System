// Author: Anushka
// Date: 2026-12-02
// Purpose: FluentValidation rules for Communication Outbox and Template API requests (FR-COM-02).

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
}
