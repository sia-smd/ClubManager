namespace pool.Models
{
    public enum ResultType { warning, error, success, info, question }
    public class ApiResult<T>
    {
        public ResultType TypeInt { get; set; } = ResultType.success;
        public string Type { get; set; } = ResultType.success.ToString();

        public string Title { get; set; } = "";
        public string Message { get; set; } = "";
        public string Code { get; set; } = "0";
        public T? Data { get; set; }

        public ApiResult()
        {
        }

        public ApiResult(T data)
        {
            Data = data;
        }

        public static ApiResult<T> Create<T>(T data, ResultType type, string message = "", string title = "")
        {
            return new ApiResult<T>()
            {
                Data = data,
                TypeInt = type,
                Type = type.ToString(),
                Title = title,
                Message = message
            };
        }
    }

    public class ApiFailedResult<T> : ApiResult<T>
    {
        public static ApiFailedResult<T> Create(string message = "خطا در سرور", string title = "خطا")
        {
            return new ApiFailedResult<T>(message, title);
        }

        public ApiFailedResult(string message = "خطا در سرور", string title = "خطا") : base()
        {
            TypeInt = ResultType.error;
            Type = ResultType.error.ToString();
            Title = title;
            Message = message;
            Code = "1";
        }
    }

    public class ApiSuccessResult<T> : ApiResult<T>
    {
        public static ApiSuccessResult<T> Create(T data, int recordCount, string title = "", string message = "")
        {
            return new ApiSuccessResult<T>(data, recordCount, title, message);
        }

        public static ApiSuccessResult<T> Create(T data, string title = "", string message = "")
        {
            return Create(data, 0, title, message);
        }

        public ApiSuccessResult(T data, int recordCount, string title = "", string message = "") : base(data)
        {
            Data = data;
            Type = ResultType.success.ToString();
            TypeInt = ResultType.success;
            Title = title;
            Message = message;
            Code = "0";
        }
    }


}