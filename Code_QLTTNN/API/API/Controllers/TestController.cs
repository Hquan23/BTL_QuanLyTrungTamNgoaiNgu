using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using DAL.Helper;
using Microsoft.Data.SqlClient;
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

        // Kiểm tra kết nối cơ sở dữ liệu bằng Dapper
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
                    error = ex.ToString()
                });
            }
        }
        [HttpGet("database-direct")]
        public IActionResult CheckDatabaseDirect()
        {
            // Điều chỉnh tên máy chủ cho phù hợp với SQL Server trên máy của bạn
            var cs = @"Server=LAPTOP-VC1MHS78\SQLEXPRESS;Database=TestDB;Trusted_Connection=True;TrustServerCertificate=True;";
            try
            {
                using var conn = new SqlConnection(cs);
                conn.Open();
                using var cmd = new SqlCommand("SELECT COUNT(*) FROM dbo.TestTable", conn);
                var count = cmd.ExecuteScalar();
                return Ok(new { message = "Kết nối thành công", rows = count });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "Kết nối thất bại", error = ex.ToString() });
            }
        }
    }
}
