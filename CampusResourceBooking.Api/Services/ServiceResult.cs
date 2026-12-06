namespace CampusResourceBooking.Api.Services
{
    // Why an operation failed. Controllers map this to an HTTP status code.
    public enum ServiceError
    {
        None = 0,
        NotFound,   // 404
        Forbidden,  // 403
        Conflict,   // 409 (double-booking, concurrent change, resource still in use)
        Invalid,    // 422 (valid JSON but breaks a business rule)
        Unauthorized, // 401 (wrong email or password)
        LockedOut   // 429 (too many failed sign-in attempts)
    }

    public class ServiceResult
    {
        public ServiceError Error { get; init; }

        public string? Message { get; init; }

        public bool Succeeded => Error == ServiceError.None;

        public static ServiceResult Ok() => new();

        public static ServiceResult Fail(ServiceError error, string message)
            => new() { Error = error, Message = message };
    }

    public class ServiceResult<T> : ServiceResult
    {
        public T? Value { get; init; }

        public static ServiceResult<T> Ok(T value) => new() { Value = value };

        public static new ServiceResult<T> Fail(ServiceError error, string message)
            => new() { Error = error, Message = message };
    }
}
