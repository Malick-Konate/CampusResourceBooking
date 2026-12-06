using CampusResourceBooking.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace CampusResourceBooking.Api.Controllers
{
    // Shared helpers so every controller answers errors the same way (ProblemDetails JSON)
    public abstract class ApiControllerBase : ControllerBase
    {
        protected CurrentUser? GetCurrentUser() => User.ToCurrentUser();

        protected IActionResult ErrorResult(ServiceResult result)
        {
            var (status, title) = result.Error switch
            {
                ServiceError.NotFound => (StatusCodes.Status404NotFound, "Not Found"),
                ServiceError.Forbidden => (StatusCodes.Status403Forbidden, "Forbidden"),
                ServiceError.Conflict => (StatusCodes.Status409Conflict, "Conflict"),
                ServiceError.Invalid => (StatusCodes.Status422UnprocessableEntity, "Unprocessable Entity"),
                ServiceError.Unauthorized => (StatusCodes.Status401Unauthorized, "Unauthorized"),
                ServiceError.LockedOut => (StatusCodes.Status429TooManyRequests, "Too Many Requests"),
                _ => (StatusCodes.Status500InternalServerError, "Error")
            };

            return Problem(detail: result.Message, statusCode: status, title: title);
        }
    }
}
