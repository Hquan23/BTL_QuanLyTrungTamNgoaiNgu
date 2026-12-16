using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using DAL.Helper;
namespace API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class TestController : ControllerBase
    {
        private readonly IDatabaseHelper _databaseHelper;

        public TestController(IDatabaseHelper databaseHelper)
        {
            _databaseHelper = databaseHelper;
        }

        // Kiểm tra API
        [HttpGet("hello")]
        public IActionResult Hello()
        {
            return Ok(new
            {
                message = "API hoạt động thành công!"
            });
        }

        // Kiểm tra kết nối Database bằng Dapper
        [HttpGet("database")]
        public IActionResult CheckDatabase()
        {
            try
            {
                int result = _databaseHelper.ExecuteScalar<int>("SELECT 1");

                return Ok(new
                {
                    message = "Kết nối Database thành công!",
                    result = result
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    message = "Kết nối Database thất bại!",
                    error = ex.Message
                });
            }
        }
    }
}
