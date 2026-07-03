using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Ph.EasyApply.Abstractions.Models;

namespace Ph.EasyApply.Filters
{
    internal static partial class ApplicationApiProblemDetailsFactory
    {
        public static ProblemDetails CreateProblemDetails(
            string instance,
            int statusCode,
            string title,
            string detail)
        {
            return new ProblemDetails
            {
                Status = statusCode,
                Title = title,
                Detail = detail,
                Instance = instance
            };
        }

        public static ProblemDetails CreateSubmissionProblemDetails(
            string instance,
            int statusCode,
            string title,
            string detail,
            ApplicationSubmissionErrorCode code,
            int? upstreamStatus = null)
        {
            var problem = CreateProblemDetails(instance, statusCode, title, detail);
            problem.Extensions["code"] = code.ToString();

            if (upstreamStatus.HasValue)
            {
                problem.Extensions["upstreamStatus"] = upstreamStatus.Value;
            }

            return problem;
        }

        public static ProblemDetails CreateSubmissionProblemDetails(string instance, ApplicationSubmissionException exception)
        {
            var statusCode = GetSubmissionStatusCode(exception.Code);
            var problem = CreateSubmissionProblemDetails(
                instance,
                statusCode,
                "Submission failed",
                exception.Message,
                exception.Code,
                exception.UpstreamStatus);

            if (exception.Errors is { Count: > 0 })
            {
                problem.Extensions["errors"] = exception.Errors;
            }

            return problem;
        }

        public static ProblemDetails CreateJobNotFoundProblemDetails(string instance, ApplicationJobNotFoundException exception)
        {
            var problem = CreateProblemDetails(instance, StatusCodes.Status404NotFound, "Not found", exception.Message);

            if (exception.Content is not null)
            {
                problem.Extensions["jobNotFoundContent"] = exception.Content;
            }

            return problem;
        }

        public static ValidationProblemDetails CreateValidationProblemDetails(string instance, ModelStateDictionary modelState)
        {
            var errors = modelState
                .Where(x => x.Value is { Errors.Count: > 0 })
                .ToDictionary(
                    x => NormalizeKey(x.Key),
                    x => x.Value!.Errors
                        .Select(e => string.IsNullOrWhiteSpace(e.ErrorMessage) ? "The request is invalid." : e.ErrorMessage)
                        .ToArray(),
                    StringComparer.OrdinalIgnoreCase);

            var problem = new ValidationProblemDetails(errors)
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Invalid request",
                Detail = "The application payload is missing required fields or contains invalid data.",
                Instance = instance
            };

            problem.Extensions["code"] = ApplicationSubmissionErrorCode.InvalidRequest.ToString();
            return problem;
        }

        public static int GetSubmissionStatusCode(ApplicationSubmissionErrorCode code)
        {
            return code switch
            {
                ApplicationSubmissionErrorCode.AlreadyApplied => StatusCodes.Status409Conflict,
                ApplicationSubmissionErrorCode.CandidateCreationFailed => StatusCodes.Status422UnprocessableEntity,
                ApplicationSubmissionErrorCode.UpstreamSubmitFailed => StatusCodes.Status502BadGateway,
                ApplicationSubmissionErrorCode.InvalidRequest or
                ApplicationSubmissionErrorCode.EmptyPayload or
                ApplicationSubmissionErrorCode.InvalidJson or
                ApplicationSubmissionErrorCode.CandidateMissing => StatusCodes.Status400BadRequest,
                _ => StatusCodes.Status500InternalServerError
            };
        }

        private static string NormalizeKey(string key)
        {
            if (string.IsNullOrWhiteSpace(key))
            {
                return string.Empty;
            }

            var normalized = key;
            foreach (var prefix in new[] { "request.", "route.", "query." })
            {
                if (normalized.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                {
                    normalized = normalized[prefix.Length..];
                    break;
                }
            }

            if (string.IsNullOrWhiteSpace(normalized))
            {
                return string.Empty;
            }

            return PropertySegmentRegex().Replace(normalized, static match =>
            {
                var value = match.Value;
                return string.IsNullOrEmpty(value)
                    ? value
                    : char.ToLowerInvariant(value[0]) + value[1..];
            });
        }

        [GeneratedRegex(@"(?<=^|\.)([A-Z][A-Za-z0-9]*)(?=(\[|\.|$))")]
        private static partial Regex PropertySegmentRegex();
    }
}
