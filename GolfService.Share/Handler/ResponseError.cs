namespace GolfService.Share.Handler;
public class ResponseError
{
    public string Message { get; set; }
    public int StatusCode { get; set; }
    public string Error { get; set; }
    public ResponseError(string message, int statusCode, string error)
    {
        Message = message;
        StatusCode = statusCode;
        Error = error;
    }
}

// yêu cầu này bị lỗi - 400
public class BadRequestException : Exception
{
    public BadRequestException(string message = "Bad Request") : base(message) { }
}

//  Bị cấm truy nhập - 401
public class UnauthorizedException : Exception
{
    public UnauthorizedException(string message = "Unauthorized") : base(message) { }
}

// không có quyền truy nhập - 403
public class ForbiddenException : Exception
{
    public ForbiddenException(string message = "Forbidden") : base(message) { }
}

// không tìm thấy - 404
public class NotFoundException : Exception
{
    public NotFoundException(string message = "Not Found") : base(message) { }
}

// không được phép - 405
public class ConflictException : Exception
{
    public ConflictException(string message = "Conflict") : base(message) { }
}


// không thể xử lý yêu cầu - 422
public class UnprocessableEntityException : Exception
{
    public UnprocessableEntityException(string message = "Unprocessable Entity") : base(message) { }
}

// quá nhiều yêu cầu - 429
public class TooManyRequestsException : Exception
{
    public TooManyRequestsException(string message = "Too Many Requests") : base(message) { }
}


// lỗi máy chủ nội bộ - 500
public class InternalServerErrorException : Exception
{
    public InternalServerErrorException(string message = "Internal Server Error") : base(message) { }
}

// dịch vụ không khả dụng - 503
public class ServiceUnavailableException : Exception
{
    public ServiceUnavailableException(string message = "Service Unavailable") : base(message) { }
}
