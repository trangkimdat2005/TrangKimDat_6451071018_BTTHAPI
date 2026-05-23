namespace FacebookApiBackend.Models;

public class ApiResponse<T>
{
    public bool Success { get; set; }
    public T? Data { get; set; }
    public string? Message { get; set; }
    public ApiError? Error { get; set; }

    public static ApiResponse<T> SuccessResponse(T data, string? message = null)
    {
        return new ApiResponse<T>
        {
            Success = true,
            Data = data,
            Message = message
        };
    }

    public static ApiResponse<T> ErrorResponse(string message, string? code = null, int statusCode = 500)
    {
        return new ApiResponse<T>
        {
            Success = false,
            Error = new ApiError
            {
                Message = message,
                Code = code,
                StatusCode = statusCode
            }
        };
    }
}

public class ApiResponse
{
    public bool Success { get; set; }
    public string? Message { get; set; }
    public ApiError? Error { get; set; }

    public static ApiResponse SuccessResponse(string? message = null)
    {
        return new ApiResponse
        {
            Success = true,
            Message = message
        };
    }

    public static ApiResponse ErrorResponse(string message, string? code = null, int statusCode = 500)
    {
        return new ApiResponse
        {
            Success = false,
            Error = new ApiError
            {
                Message = message,
                Code = code,
                StatusCode = statusCode
            }
        };
    }
}

public class ApiError
{
    public string? Message { get; set; }
    public string? Code { get; set; }
    public int StatusCode { get; set; }
}
