// Author: Anushka
// Date: 2026-12-03
// Purpose: Shared base controller providing FluentValidation and X-Correlation-ID helpers for Communication API controllers.

using CMS.Models.Common;
using FluentValidation;
using Microsoft.AspNetCore.Mvc;

namespace CMS.Api.Controllers.Communication
{
    public abstract class CommunicationApiControllerBase : ControllerBase
    {
        private readonly IServiceProvider _serviceProvider;

        protected CommunicationApiControllerBase(IServiceProvider serviceProvider)
        {
            ArgumentNullException.ThrowIfNull(serviceProvider);
            _serviceProvider = serviceProvider;
        }

        protected async Task ValidateAsync<T>(T model, CancellationToken cancellationToken)
        {
            var validator = _serviceProvider.GetService<IValidator<T>>();
            if (validator != null)
            {
                await validator.ValidateAndThrowAsync(model, cancellationToken).ConfigureAwait(false);
            }
        }

        protected string GetCorrelationId()
        {
            return HttpContext.Items.TryGetValue(SecurityConstants.CorrelationIdHeader, out var value)
                ? value?.ToString() ?? HttpContext.TraceIdentifier
                : HttpContext.TraceIdentifier;
        }
    }
}
