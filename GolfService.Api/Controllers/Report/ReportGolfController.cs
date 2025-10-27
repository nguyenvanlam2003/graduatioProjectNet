using GolfService.Api.Controllers.BaseApi;
using GolfService.Application.Common.Dtos.Reports.CourseMembershipSummary.RequestDto;
using GolfService.Application.Reports.CourseMembershipSummary.Queries;
using GolfService.Application.Reports.RatioNewRenew.Queries;
using GolfService.Application.Reports.RenenueService.Queries;
using GolfService.Application.Reports.ReportAnalyzePeakHourRetail.Queries;
using GolfService.Application.Reports.ReportCustomerComeback.Queries;
using GolfService.Application.Reports.ReportEfficiencyLessonEachHlv.Queries;
using GolfService.Application.Reports.ReportMeasurComboVsSingleService.Queries;
using GolfService.Application.Reports.ReportNumberMemberBuyCourse;
using GolfService.Application.Reports.ReportNumberPrdSvcThisYearLastyear.Queries;
using GolfService.Application.Reports.ReportProgramPromotion;
using GolfService.Application.Reports.ReportRetailBehavior;
using GolfService.Application.Reports.ReportRevenueFromHlvBySbdd;
using GolfService.Application.Reports.ReportRevenueHlv.Queries;
using GolfService.Application.Reports.ReportSegmentMemberByValue.Queries;
using GolfService.Application.Reports.ReportServiceCustomerOdd.Queries;
using GolfService.Application.Reports.ReportTeachingAssistantDailySchedule;
using GolfService.Application.Reports.ReportTypeMemberAndSeniorMember.Queries;
using GolfService.Application.Reports.RevenueService.Queries;
using GolfService.Application.Kpi.Queries;
using GolfService.Application.Common.Dtos.Kpi.RequestDto;
using GolfService.Share.Handler;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Swashbuckle.AspNetCore.Annotations;
using static System.Runtime.InteropServices.JavaScript.JSType;
namespace GolfService.Api.Properties.Controllers.Report
{
    [Route("api/report/gym/")]
    [ApiController]
    public class ReportGolfController : BaseApiController
    {
        private readonly IMediator _mediator;
        public ReportGolfController(IMediator mediator)
        {
            _mediator = mediator;
        }

        #region report proportion */
        [SwaggerOperation(Summary = "Báo cáo tỷ lệ new/renew học viên", Description = "by_month_or_precious 1 quý 2 tháng | type_package 1 là new 2 là renew")]
        [HttpGet("ratio-new-renew")]
        public async Task<IActionResult> ReportProportion(
            [FromQuery] int year,
            [FromQuery] int by_month_or_precious, // 1 là theo tháng | 2 là theo quý
            [FromQuery] int[]? employeeIds, // Danh sách id nhân viên
            [FromQuery] int? type_package, // 1: new, 2: renew
            CancellationToken cancellation)
        {
            try
            {

                var result = await _mediator.Send(new RatioNewRenewQuery
                {
                    year = year,
                    by_month_or_precious = by_month_or_precious,
                    employeeIds = employeeIds?.ToList(),
                    type_package = type_package
                });
                return Ok(result);
            }
            catch (BadRequestException ex)
            {
                var responseError = new ResponseError(
                 message: ex.Message,
                 statusCode: StatusCodes.Status404NotFound,
                 error: "Resource not found"
                 );
                return NotFound(responseError);
            }
            catch (InternalServerErrorException ex)
            {
                var responseError = new ResponseError(
                 message: ex.Message,
                 statusCode: StatusCodes.Status500InternalServerError,
                 error: "Internal server error"
                 );
                return StatusCode(StatusCodes.Status500InternalServerError, responseError);
            }
        }

        [SwaggerOperation(Summary = "Báo cáo tỷ lệ new/renew học viên xuất excel", Description = "Trả về dữ thống kê có kèm theo điều kiện lọc.")]
        [HttpGet("ratio-new-renew-export-excel")]
        public async Task<IActionResult> ReportProportionExportExcel(
            [FromQuery] string topic,
            [FromQuery] int year,
            [FromQuery] int by_month_or_precious, // 1 là theo tháng | 2 là theo quý
            [FromQuery] int[]? employeeIds, // Danh sách id nhân viên
            [FromQuery] int? type_package, // 1: new, 2: renew
            CancellationToken cancellation)
        {
            try
            {

                var result = await _mediator.Send(new ReportProportionNewRenewExportExcelQueries
                {
                    topic = topic,
                    year = year,
                    by_month_or_precious = by_month_or_precious,
                    employeeIds = employeeIds?.ToList(),
                    type_package = type_package
                });
                var response = new
                {
                    meta = new
                    {
                        status_code = 0,
                        message = "Thành công"
                    },
                    data = result
                };
                return Ok(response);
            }
            catch (BadRequestException ex)
            {
                var responseError = new ResponseError(
                 message: ex.Message,
                 statusCode: StatusCodes.Status404NotFound,
                 error: "Resource not found"
                 );
                return NotFound(responseError);
            }
            catch (InternalServerErrorException ex)
            {
                var responseError = new ResponseError(
                 message: ex.Message,
                 statusCode: StatusCodes.Status500InternalServerError,
                 error: "Internal server error"
                 );
                return StatusCode(StatusCodes.Status500InternalServerError, responseError);
            }
        }



        [SwaggerOperation(Summary = "Báo cáo tỷ lệ new/renew học viên truy xuất nguơc", Description = "Trả về dữ thống kê có kèm theo điều kiện lọc.")]
        [HttpGet("ratio-new-renew-reverse")]
        public async Task<IActionResult> ReportProportionReverse(
            [FromQuery] int id_hlv,
            [FromQuery] string by_month_or_precious, // 1 là theo tháng | 2 là theo quý
            [FromQuery] string type_package, // 1: new, 2: renew
            CancellationToken cancellation)
        {
            try
            {

                var result = await _mediator.Send(new ExportRatioNewRenewQuery
                {
                    id_hlv = id_hlv,
                    by_month_or_quarter = by_month_or_precious,
                    type_package = type_package
                });
                return Ok(result);
            }
            catch (BadRequestException ex)
            {
                var responseError = new ResponseError(
                 message: ex.Message,
                 statusCode: StatusCodes.Status404NotFound,
                 error: "Resource not found"
                 );
                return NotFound(responseError);
            }
            catch (InternalServerErrorException ex)
            {
                var responseError = new ResponseError(
                 message: ex.Message,
                 statusCode: StatusCodes.Status500InternalServerError,
                 error: "Internal server error"
                 );
                return StatusCode(StatusCodes.Status500InternalServerError, responseError);
            }
        }

        [SwaggerOperation(Summary = "Báo cáo tỷ lệ new/renew học viên truy xuất nguơc", Description = "Trả về dữ thống kê có kèm theo điều kiện lọc.")]
        [HttpGet("ratio-new-renew-reverse-export-excel")]
        public async Task<IActionResult> ReportProportionReverseExportExcel(
            [FromQuery] string topic,
            [FromQuery] int id_hlv,
            [FromQuery] string by_month_or_precious, // 1 là theo tháng | 2 là theo quý
            [FromQuery] string type_package, // 1: new, 2: renew
            CancellationToken cancellation)
        {
            try
            {

                var result = await _mediator.Send(new ReportProportionNRReverseExportExcelQueries
                {
                    topic = topic,
                    id_hlv = id_hlv,
                    by_month_or_precious = by_month_or_precious,
                    type_package = type_package
                });
                var response = new
                {
                    meta = new
                    {
                        status_code = 0,
                        message = "Thành công"
                    },
                    data = result
                };
                return Ok(response);
            }
            catch (BadRequestException ex)
            {
                var responseError = new ResponseError(
                 message: ex.Message,
                 statusCode: StatusCodes.Status404NotFound,
                 error: "Resource not found"
                 );
                return NotFound(responseError);
            }
            catch (InternalServerErrorException ex)
            {
                var responseError = new ResponseError(
                 message: ex.Message,
                 statusCode: StatusCodes.Status500InternalServerError,
                 error: "Internal server error"
                 );
                return StatusCode(StatusCodes.Status500InternalServerError, responseError);
            }
        }



        #endregion
        #region report course and tag member

        [SwaggerOperation(Summary = "Báo cáo loại khóa học và thẻ hội viên được bán trong tháng.", Description = "Trả về dữ thống kê có kèm theo điều kiện lọc.")]
        [HttpGet("course-member")]
        public async Task<IActionResult> GetListCourseMemberAsync([FromQuery] CourseMemberFilterDto courseMemberFilter, CancellationToken cancellation)
        {
            var request = HttpContext.Request;
            string fullUrl = $"{request.Scheme}://{request.Host}{request.Path}";
            var result = await Mediator.Send(new CourseMemberQuery
            {
                CourseMemberFilterDto = courseMemberFilter,
                FullUrl = fullUrl,
                CancellationToken = cancellation
            });
            return Content(result, "application/json");
        }

        [SwaggerOperation(Summary = "Xuất báo cáo loại khóa học và thẻ hội viên được bán trong tháng", Description = "Trả về dữ thống kê có kèm theo điều kiện lọc.")]
        [HttpGet("export-course-member")]
        public async Task<IActionResult> ExportExcellCourseMemberAsync([FromQuery] ExportCourseMemberFilterDto exportCourseMemberFilterDto, CancellationToken cancellation)
        {
            var result = await Mediator.Send(new ExportCourseMemberQuery
            {
                CourseMemberFilterDto = exportCourseMemberFilterDto,
                CancellationToken = cancellation
            });
            return Ok(result);
        }
        #endregion
        #region report revenue service

        [SwaggerOperation(Summary = "Báo cáo doanh thu dịch vụ", Description = "1 theo tháng , 2 là theo quý")]
        [HttpGet("report-revenue-service")]
        public async Task<IActionResult> ReportRevenueServiceAsync(
            [FromQuery] int year,
            [FromQuery] int by_month_or_precious, // 1 là theo tháng | 2 là theo quý
            CancellationToken cancellation)
        {
            try
            {

                var result = await _mediator.Send(new ReportRevenueServiceQuery
                {
                    year = year,
                    by_month_or_precious = by_month_or_precious
                });
                return Ok(result);
            }
            catch (BadRequestException ex)
            {
                var responseError = new ResponseError(
                 message: ex.Message,
                 statusCode: StatusCodes.Status404NotFound,
                 error: "Resource not found"
                 );
                return NotFound(responseError);
            }
            catch (InternalServerErrorException ex)
            {
                var responseError = new ResponseError(
                 message: ex.Message,
                 statusCode: StatusCodes.Status500InternalServerError,
                 error: "Internal server error"
                 );
                return StatusCode(StatusCodes.Status500InternalServerError, responseError);
            }
        }

        [SwaggerOperation(Summary = "Xuất báo cáo doanh thu dịch vụ", Description = "1 theo tháng , 2 là theo quý")]
        [HttpGet("export-report-revenue-service")]
        public async Task<IActionResult> ExportReportRevenueServiceAsync(
            [FromQuery] string topic,
            [FromQuery] int year,
            [FromQuery] int by_month_or_precious, // 1 là theo tháng | 2 là theo quý
            CancellationToken cancellation)
        {
            try
            {
                var result = await _mediator.Send(new ExportExcelRevenueServiceQuery
                {
                    topic = topic,
                    year = year,
                    by_month_or_precious = by_month_or_precious
                });
                var response = new
                {
                    meta = new
                    {
                        status_code = 0,
                        message = "Thành công"
                    },
                    data = result
                };
                return Ok(response);
            }
            catch (BadRequestException ex)
            {
                var responseError = new ResponseError(
                 message: ex.Message,
                 statusCode: StatusCodes.Status404NotFound,
                 error: "Resource not found"
                 );
                return NotFound(responseError);
            }
            catch (InternalServerErrorException ex)
            {
                var responseError = new ResponseError(
                 message: ex.Message,
                 statusCode: StatusCodes.Status500InternalServerError,
                 error: "Internal server error"
                 );
                return StatusCode(StatusCodes.Status500InternalServerError, responseError);
            }
        }
        #endregion
        #region report revenue HLV
        [SwaggerOperation(Summary = "Báo cáo doanh thu theo Huấn luyện viên", Description = "1 theo tháng , 2 là theo quý")]
        [HttpGet("report-revenue-hlv")]
        public async Task<IActionResult> ReportRevenueHLV(
            [FromQuery] int year,
            [FromQuery] int by_month_or_precious, // 1 là theo tháng | 2 là theo quý,
            [FromQuery] int[] employeeIds,
            CancellationToken cancellation)
        {
            try
            {

                var result = await _mediator.Send(new ReportRevenueHlvQueries
                {
                    year = year,
                    by_month_or_quarter = by_month_or_precious,
                    employeeIds = employeeIds,
                });
                return Ok(result);
            }
            catch (BadRequestException ex)
            {
                var responseError = new ResponseError(
                 message: ex.Message,
                 statusCode: StatusCodes.Status404NotFound,
                 error: "Resource not found"
                 );
                return NotFound(responseError);
            }
            catch (InternalServerErrorException ex)
            {
                var responseError = new ResponseError(
                 message: ex.Message,
                 statusCode: StatusCodes.Status500InternalServerError,
                 error: "Internal server error"
                 );
                return StatusCode(StatusCodes.Status500InternalServerError, responseError);
            }
        }

        [SwaggerOperation(Summary = "xuất excel Báo cáo doanh thu theo Huấn luyện viên", Description = "1 theo tháng , 2 là theo quý")]
        [HttpGet("report-revenue-export-excel-hlv")]
        public async Task<IActionResult> ReportRevenueHLVExportExcel(
            [FromQuery] string topic,
            [FromQuery] int year,
            [FromQuery] int by_month_or_precious, // 1 là theo tháng | 2 là theo quý,
            [FromQuery] int[] employeeIds,
            CancellationToken cancellation)
        {
            try
            {

                var result = await _mediator.Send(new ReportRevenueHlvExportExcelQueries
                {
                    topic = topic,
                    year = year,
                    by_month_or_precious = by_month_or_precious,
                    employeeIds = employeeIds,
                });
                var response = new
                {
                    meta = new
                    {
                        status_code = 0,
                        message = "Thành công"
                    },
                    data = result
                };
                return Ok(response);
            }
            catch (BadRequestException ex)
            {
                var responseError = new ResponseError(
                 message: ex.Message,
                 statusCode: StatusCodes.Status404NotFound,
                 error: "Resource not found"
                 );
                return NotFound(responseError);
            }
            catch (InternalServerErrorException ex)
            {
                var responseError = new ResponseError(
                 message: ex.Message,
                 statusCode: StatusCodes.Status500InternalServerError,
                 error: "Internal server error"
                 );
                return StatusCode(StatusCodes.Status500InternalServerError, responseError);
            }
        }

        [SwaggerOperation(Summary = "Xuất báo cáo doanh thu hlv truy xuất ngược", Description = "1 theo tháng , 2 là theo quý")]
        [HttpGet("report-revenue-reverse-hlv")]
        public async Task<IActionResult> ExportReportRevenueServiceAsync(
            [FromQuery] string by_month_or_precious, // 1 là theo tháng | 2 là theo quý
            [FromQuery] int id_hlv,
            CancellationToken cancellation)
        {
            try
            {
                var result = await _mediator.Send(new ReportRevenueReverseHlvQueries
                {
                    by_month_or_quarter = by_month_or_precious,
                    id_hlv = id_hlv
                });
                return Ok(result);
            }
            catch (BadRequestException ex)
            {
                var responseError = new ResponseError(
                 message: ex.Message,
                 statusCode: StatusCodes.Status404NotFound,
                 error: "Resource not found"
                 );
                return NotFound(responseError);
            }
            catch (InternalServerErrorException ex)
            {
                var responseError = new ResponseError(
                 message: ex.Message,
                 statusCode: StatusCodes.Status500InternalServerError,
                 error: "Internal server error"
                 );
                return StatusCode(StatusCodes.Status500InternalServerError, responseError);
            }
        }

        [SwaggerOperation(Summary = "Xuất excel báo cáo doanh thu hlv truy xuất ngược", Description = "1 theo tháng , 2 là theo quý")]
        [HttpGet("report-revenue-reverse-export-excel-hlv")]
        public async Task<IActionResult> ExportReportRevenueServiceAsync(
              [FromQuery] string topic,
              [FromQuery] string by_month_or_precious, /* 2025-07 or 2025-Q1 */
              [FromQuery] int id_hlv,
        CancellationToken cancellation)
        {
            try
            {
                var result = await _mediator.Send(new ReportRevenueHlvReverseExportExcelQueries
                {
                    topic = topic,
                    by_month_or_precious = by_month_or_precious,
                    id_hlv = id_hlv
                });

                var response = new
                {
                    meta = new
                    {
                        status_code = 0,
                        message = "Thành công"
                    },
                    data = result
                };
                return Ok(response);
            }
            catch (BadRequestException ex)
            {
                var responseError = new ResponseError(
                 message: ex.Message,
                 statusCode: StatusCodes.Status404NotFound,
                 error: "Resource not found"
                 );
                return NotFound(responseError);
            }
            catch (InternalServerErrorException ex)
            {
                var responseError = new ResponseError(
                 message: ex.Message,
                 statusCode: StatusCodes.Status500InternalServerError,
                 error: "Internal server error"
                 );
                return StatusCode(StatusCodes.Status500InternalServerError, responseError);
            }
        }
        #endregion
        #region report revenue from hlv by doanh thu theo số buổi dã dạy
        [SwaggerOperation(Summary = "Báo cáo doanh thu theo số buổi đã dạy", Description = "1 theo tháng , 2 là theo quý")]
        [HttpGet("report-revenue-from-hlv")]
        public async Task<IActionResult> ReportRevenueFromHlv(
            [FromQuery] int year,
            [FromQuery] int by_month_or_precious, // 1 là theo tháng | 2 là theo quý,
            [FromQuery] int[] employeeIds,
            CancellationToken cancellation)
        {
            try
            {
                var result = await _mediator.Send(new ReportRevenueFromHlvQueries
                {
                    year = year,
                    by_month_or_precious = by_month_or_precious,
                    employeeIds = employeeIds,
                });
                return Ok(result);
            }
            catch (BadRequestException ex)
            {
                var responseError = new ResponseError(
                 message: ex.Message,
                 statusCode: StatusCodes.Status404NotFound,
                 error: "Resource not found"
                 );
                return NotFound(responseError);
            }
            catch (InternalServerErrorException ex)
            {
                var responseError = new ResponseError(
                 message: ex.Message,
                 statusCode: StatusCodes.Status500InternalServerError,
                 error: "Internal server error"
                 );
                return StatusCode(StatusCodes.Status500InternalServerError, responseError);
            }
        }

        [SwaggerOperation(Summary = "xuất excel Báo cáo doanh thu từ Huấn Luyện Viên theo số buổi đã dạy", Description = "1 theo tháng , 2 là theo quý")]
        [HttpGet("report-revenue-export-excel-from-hlv")]
        public async Task<IActionResult> ReportRevenueFromHlvExportExcel(
            [FromQuery] string topic,
            [FromQuery] int year,
            [FromQuery] int by_month_or_precious, // 1 là theo tháng | 2 là theo quý,
            [FromQuery] int[] employeeIds,
            CancellationToken cancellation)
        {
            try
            {
                var result = await _mediator.Send(new ReportRevenueFromHlvExportExcelQueries
                {
                    topic = topic,
                    year = year,
                    by_month_or_precious = by_month_or_precious,
                    employeeIds = employeeIds,
                });
                var response = new
                {
                    meta = new
                    {
                        status_code = 0,
                        message = "Thành công"
                    },
                    data = result
                };
                return Ok(response);
            }
            catch (BadRequestException ex)
            {
                var responseError = new ResponseError(
                 message: ex.Message,
                 statusCode: StatusCodes.Status404NotFound,
                 error: "Resource not found"
                 );
                return NotFound(responseError);
            }
            catch (InternalServerErrorException ex)
            {
                var responseError = new ResponseError(
                 message: ex.Message,
                 statusCode: StatusCodes.Status500InternalServerError,
                 error: "Internal server error"
                 );
                return StatusCode(StatusCodes.Status500InternalServerError, responseError);
            }
        }

        [SwaggerOperation(Summary = "báo cáo doanh thu từ hlv truy xuất ngược")]
        [HttpGet("report-revenue-from-hlv-reverse")]
        public async Task<IActionResult> ReportRevenueFromHlvReverse(
            [FromQuery] string by_month_or_precious, // 1 là theo tháng | 2 là theo quý
            [FromQuery] int id_hlv,
            CancellationToken cancellation)
        {
            try
            {
                var result = await _mediator.Send(new ReportRevenueFromHlvReverseQueries
                {
                    by_month_or_quarter = by_month_or_precious,
                    id_hlv = id_hlv
                });
                return Ok(result);
            }
            catch (BadRequestException ex)
            {
                var responseError = new ResponseError(
                 message: ex.Message,
                 statusCode: StatusCodes.Status404NotFound,
                 error: "Resource not found"
                 );
                return NotFound(responseError);
            }
            catch (InternalServerErrorException ex)
            {
                var responseError = new ResponseError(
                 message: ex.Message,
                 statusCode: StatusCodes.Status500InternalServerError,
                 error: "Internal server error"
                 );
                return StatusCode(StatusCodes.Status500InternalServerError, responseError);
            }
        }

        [SwaggerOperation(Summary = "Xuất excel báo cáo doanh thu từ hlv theo số buổi đã dạy truy xuất ngược", Description = "1 theo tháng , 2 là theo quý")]
        [HttpGet("report-revenue-reverse-export-excel-_from_hlv")]
        public async Task<IActionResult> ReportRevenueFromHlvReverseExportExcel(
              [FromQuery] string topic,
              [FromQuery] string by_month_or_precious, /* 2025-07 or 2025-Q1 */
              [FromQuery] int id_hlv,
        CancellationToken cancellation)
        {
            try
            {
                var result = await _mediator.Send(new ReportRevenueFromHlvReverseExportExcelQueries
                {
                    topic = topic,
                    by_month_or_precious = by_month_or_precious,
                    id_hlv = id_hlv
                });

                var response = new
                {
                    meta = new
                    {
                        status_code = 0,
                        message = "Thành công"
                    },
                    data = result
                };
                return Ok(response);
            }
            catch (BadRequestException ex)
            {
                var responseError = new ResponseError(
                 message: ex.Message,
                 statusCode: StatusCodes.Status404NotFound,
                 error: "Resource not found"
                 );
                return NotFound(responseError);
            }
            catch (InternalServerErrorException ex)
            {
                var responseError = new ResponseError(
                 message: ex.Message,
                 statusCode: StatusCodes.Status500InternalServerError,
                 error: "Internal server error"
                 );
                return StatusCode(StatusCodes.Status500InternalServerError, responseError);
            }
        }
        #endregion
        #region report service customer odd
        [SwaggerOperation(Summary = "Báo cáo dịch vụ khách hàng lẻ", Description = "1 theo tháng , 2 là theo quý")]
        [HttpGet("report-sv-customer-odd")]
        public async Task<IActionResult> ReportServiceCustomerOdd(
            [FromQuery] int year,
            [FromQuery] int by_month_or_precious, // 1 là theo tháng | 2 là theo quý,
            CancellationToken cancellation)
        {
            try
            {
                var result = await _mediator.Send(new ReportSvCustomerOddQueries
                {
                    year = year,
                    by_month_or_precious = by_month_or_precious,
                });
                return Ok(result);
            }
            catch (BadRequestException ex)
            {
                var responseError = new ResponseError(
                 message: ex.Message,
                 statusCode: StatusCodes.Status404NotFound,
                 error: "Resource not found"
                 );
                return NotFound(responseError);
            }
            catch (InternalServerErrorException ex)
            {
                var responseError = new ResponseError(
                 message: ex.Message,
                 statusCode: StatusCodes.Status500InternalServerError,
                 error: "Internal server error"
                 );
                return StatusCode(StatusCodes.Status500InternalServerError, responseError);
            }
        }

        [SwaggerOperation(Summary = "xuất excel Báo cáo dịch vụ khách hàng lẻ", Description = "1 theo tháng , 2 là theo quý")]
        [HttpGet("report-sv-customer-odd-export-excel")]
        public async Task<IActionResult> ReportRevenueFromHlvExportExcel(
            [FromQuery] string topic,
            [FromQuery] int year,
            [FromQuery] int by_month_or_precious, // 1 là theo tháng | 2 là theo quý,
            CancellationToken cancellation)
        {
            try
            {
                var result = await _mediator.Send(new ReportSvCustomerOddExportExcelQueries
                {
                    topic = topic,
                    year = year,
                    by_month_or_precious = by_month_or_precious,
                });
                var response = new
                {
                    meta = new
                    {
                        status_code = 0,
                        message = "Thành công"
                    },
                    data = result
                };
                return Ok(response);
            }
            catch (BadRequestException ex)
            {
                var responseError = new ResponseError(
                 message: ex.Message,
                 statusCode: StatusCodes.Status404NotFound,
                 error: "Resource not found"
                 );
                return NotFound(responseError);
            }
            catch (InternalServerErrorException ex)
            {
                var responseError = new ResponseError(
                 message: ex.Message,
                 statusCode: StatusCodes.Status500InternalServerError,
                 error: "Internal server error"
                 );
                return StatusCode(StatusCodes.Status500InternalServerError, responseError);
            }
        }

        [SwaggerOperation(Summary = "báo cáo dịch vụ khách hàng lẻ truy xuất ngược")]
        [HttpGet("report-sv-customer-odd-hlv-reverse")]
        public async Task<IActionResult> ReportRevenueFromHlvReverse(
            [FromQuery] string by_month_or_precious, // 1 là theo tháng | 2 là theo quý
            CancellationToken cancellation)
        {
            try
            {
                var result = await _mediator.Send(new ReportSvCustomerOddReverseQueries
                {
                    by_month_or_precious = by_month_or_precious,
                });
                return Ok(result);
            }
            catch (BadRequestException ex)
            {
                var responseError = new ResponseError(
                 message: ex.Message,
                 statusCode: StatusCodes.Status404NotFound,
                 error: "Resource not found"
                 );
                return NotFound(responseError);
            }
            catch (InternalServerErrorException ex)
            {
                var responseError = new ResponseError(
                 message: ex.Message,
                 statusCode: StatusCodes.Status500InternalServerError,
                 error: "Internal server error"
                 );
                return StatusCode(StatusCodes.Status500InternalServerError, responseError);
            }
        }

        [SwaggerOperation(Summary = "Xuất excel báo cáo dịch vụ khách hàng lẻ", Description = "1 theo tháng , 2 là theo quý")]
        [HttpGet("report-sv-customer-odd-reverse-export-excel")]
        public async Task<IActionResult> ReportRevenueFromHlvReverseExportExcel(
              [FromQuery] string topic,
              [FromQuery] string by_month_or_precious, /* 2025-07 or 2025-Q1 */
        CancellationToken cancellation)
        {
            try
            {
                var result = await _mediator.Send(new ReportSvCustomerOddReverseExportExcelQueries
                {
                    topic = topic,
                    by_month_or_precious = by_month_or_precious,
                });

                var response = new
                {
                    meta = new
                    {
                        status_code = 0,
                        message = "Thành công"
                    },
                    data = result
                };
                return Ok(response);
            }
            catch (BadRequestException ex)
            {
                var responseError = new ResponseError(
                 message: ex.Message,
                 statusCode: StatusCodes.Status404NotFound,
                 error: "Resource not found"
                 );
                return NotFound(responseError);
            }
            catch (InternalServerErrorException ex)
            {
                var responseError = new ResponseError(
                 message: ex.Message,
                 statusCode: StatusCodes.Status500InternalServerError,
                 error: "Internal server error"
                 );
                return StatusCode(StatusCodes.Status500InternalServerError, responseError);
            }
        }
        #endregion
        #region report program proportion
        [SwaggerOperation(Summary = "Báo cáo chương trình khuyến mãi", Description = "")]
        [HttpGet("report-program-promotion")]
        public async Task<IActionResult> ReportProgramPromotion(
        [FromQuery] int year,
        [FromQuery] List<int>? promotionIds, // 1 là theo tháng | 2 là theo quý,
        [FromQuery] int page,
        [FromQuery] int page_limit,
        CancellationToken cancellation)
        {
            try
            {
                var result = await _mediator.Send(new ReportProgramPromotionQueries
                {
                    year = year,
                    promotionIds = promotionIds,
                    page = page,
                    page_limit = page_limit,
                });
                return Ok(result);
            }
            catch (BadRequestException ex)
            {
                var responseError = new ResponseError(
                 message: ex.Message,
                 statusCode: StatusCodes.Status404NotFound,
                 error: "Resource not found"
                 );
                return NotFound(responseError);
            }
            catch (InternalServerErrorException ex)
            {
                var responseError = new ResponseError(
                 message: ex.Message,
                 statusCode: StatusCodes.Status500InternalServerError,
                 error: "Internal server error"
                 );
                return StatusCode(StatusCodes.Status500InternalServerError, responseError);
            }
        }

        [SwaggerOperation(Summary = "xuất excel Báo cáo chương trình khuyến mãi", Description = "")]
        [HttpGet("report-program-promotion-export-excel")]
        public async Task<IActionResult> ReportProgramPromotionExportExcel(
            [FromQuery] string topic,
            [FromQuery] int year,
            [FromQuery] List<int>? promotionIds,
            CancellationToken cancellation)
        {
            try
            {
                var result = await _mediator.Send(new ReportProgramPromotionExportExcelQueries
                {
                    topic = topic,
                    year = year,
                    promotionIds = promotionIds
                });
                var response = new
                {
                    meta = new
                    {
                        status_code = 0,
                        message = "Thành công"
                    },
                    data = result
                };
                return Ok(response);
            }
            catch (BadRequestException ex)
            {
                var responseError = new ResponseError(
                 message: ex.Message,
                 statusCode: StatusCodes.Status404NotFound,
                 error: "Resource not found"
                 );
                return NotFound(responseError);
            }
            catch (InternalServerErrorException ex)
            {
                var responseError = new ResponseError(
                 message: ex.Message,
                 statusCode: StatusCodes.Status500InternalServerError,
                 error: "Internal server error"
                 );
                return StatusCode(StatusCodes.Status500InternalServerError, responseError);
            }
        }
        #endregion
        #region report customer comeback
        [SwaggerOperation(Summary = "Báo cáo khách hàng quay lại ", Description = "1 là tháng 2 là quý")]
        [HttpGet("report-cus-comeback")]
        public async Task<IActionResult> ReportCustomerComeback(
        [FromQuery] int year,
        [FromQuery] int by_month_or_precious, // 1 là theo tháng | 2 là theo quý,
        CancellationToken cancellation)
        {
            try
            {
                var result = await _mediator.Send(new ReportCusComebackQueries
                {
                    year = year,
                    by_month_or_precious = by_month_or_precious
                });
                return Ok(result);
            }
            catch (BadRequestException ex)
            {
                var responseError = new ResponseError(
                 message: ex.Message,
                 statusCode: StatusCodes.Status404NotFound,
                 error: "Resource not found"
                 );
                return NotFound(responseError);
            }
            catch (InternalServerErrorException ex)
            {
                var responseError = new ResponseError(
                 message: ex.Message,
                 statusCode: StatusCodes.Status500InternalServerError,
                 error: "Internal server error"
                 );
                return StatusCode(StatusCodes.Status500InternalServerError, responseError);
            }
        }

        [SwaggerOperation(Summary = "xuất excel Báo cáo khách hàng quay lại", Description = "")]
        [HttpGet("report-cus-comeback-export-excel")]
        public async Task<IActionResult> ReportCustomerComebackExportExcel(
            [FromQuery] string topic,
            [FromQuery] int year,
            [FromQuery] int by_month_or_precious, // 1 là theo tháng | 2 là theo quý,
            CancellationToken cancellation)
        {
            try
            {
                var result = await _mediator.Send(new ReportCusComebackExportExcelQueries
                {
                    topic = topic,
                    year = year,
                    by_month_or_precious = by_month_or_precious
                });
                var response = new
                {
                    meta = new
                    {
                        status_code = 0,
                        message = "Thành công"
                    },
                    data = result
                };
                return Ok(response);
            }
            catch (BadRequestException ex)
            {
                var responseError = new ResponseError(
                 message: ex.Message,
                 statusCode: StatusCodes.Status404NotFound,
                 error: "Resource not found"
                 );
                return NotFound(responseError);
            }
            catch (InternalServerErrorException ex)
            {
                var responseError = new ResponseError(
                 message: ex.Message,
                 statusCode: StatusCodes.Status500InternalServerError,
                 error: "Internal server error"
                 );
                return StatusCode(StatusCodes.Status500InternalServerError, responseError);
            }
        }
        #endregion
        #region report measur combo vs single service
        [SwaggerOperation(Summary = "Báo cáo đo lường hiệu quả bán gói combo so với dịch vụ đơn lẻ ", Description = "1 là tháng 2 là quý")]
        [HttpGet("report-measur-combo-single-service")]
        public async Task<IActionResult> ReportMeasurComboVsSingleService(
        [FromQuery] int year,
        [FromQuery] int by_month_or_precious, // 1 là theo tháng | 2 là theo quý,
        CancellationToken cancellation)
        {
            try
            {
                var result = await _mediator.Send(new ReportMeasurComboVsSingleQueries
                {
                    year = year,
                    by_month_or_precious = by_month_or_precious
                });
                return Ok(result);
            }
            catch (BadRequestException ex)
            {
                var responseError = new ResponseError(
                 message: ex.Message,
                 statusCode: StatusCodes.Status404NotFound,
                 error: "Resource not found"
                 );
                return NotFound(responseError);
            }
            catch (InternalServerErrorException ex)
            {
                var responseError = new ResponseError(
                 message: ex.Message,
                 statusCode: StatusCodes.Status500InternalServerError,
                 error: "Internal server error"
                 );
                return StatusCode(StatusCodes.Status500InternalServerError, responseError);
            }
        }

        [SwaggerOperation(Summary = "xuất excel Báo cáo đo lường hiệu quả bán gói combo so với dịch vụ đơn lẻ ", Description = "")]
        [HttpGet("report-measur-combo-single-service-export-excel")]
        public async Task<IActionResult> ReportMeasurComboVsSingleServiceExportExcel(
            [FromQuery] string topic,
            [FromQuery] int year,
            [FromQuery] int by_month_or_precious, // 1 là theo tháng | 2 là theo quý,
            CancellationToken cancellation)
        {
            try
            {
                var result = await _mediator.Send(new ReportMeasurComboVsSingleExportExcelQueries
                {
                    topic = topic,
                    year = year,
                    by_month_or_precious = by_month_or_precious
                });
                var response = new
                {
                    meta = new
                    {
                        status_code = 0,
                        message = "Thành công"
                    },
                    data = result
                };
                return Ok(response);
            }
            catch (BadRequestException ex)
            {
                var responseError = new ResponseError(
                 message: ex.Message,
                 statusCode: StatusCodes.Status404NotFound,
                 error: "Resource not found"
                 );
                return NotFound(responseError);
            }
            catch (InternalServerErrorException ex)
            {
                var responseError = new ResponseError(
                 message: ex.Message,
                 statusCode: StatusCodes.Status500InternalServerError,
                 error: "Internal server error"
                 );
                return StatusCode(StatusCodes.Status500InternalServerError, responseError);
            }
        }
        #endregion
        #region report analyze Peadk hour retail
        [SwaggerOperation(Summary = "Báo cáo phân bổ giờ cao điểm khách lẻ ", Description = "")]
        [HttpGet("report-analyze-peak-hour-retail")]
        public async Task<IActionResult> ReportAnalyzePeakHourRetail(
        [FromQuery] DateTime start_date,
        [FromQuery] DateTime end_date,
        CancellationToken cancellation)
        {
            try
            {
                var result = await _mediator.Send(new ReportAnalyzePeakHourRetailQueries
                {
                    start_date = start_date,
                    end_date = end_date
                });
                return Ok(result);
            }
            catch (BadRequestException ex)
            {
                var responseError = new ResponseError(
                 message: ex.Message,
                 statusCode: StatusCodes.Status404NotFound,
                 error: "Resource not found"
                 );
                return NotFound(responseError);
            }
            catch (InternalServerErrorException ex)
            {
                var responseError = new ResponseError(
                 message: ex.Message,
                 statusCode: StatusCodes.Status500InternalServerError,
                 error: "Internal server error"
                 );
                return StatusCode(StatusCodes.Status500InternalServerError, responseError);
            }
        }

        [SwaggerOperation(Summary = "xuất excel Báo cáo phân bổ giờ cao điểm khách lẻ ", Description = "")]
        [HttpGet("report-analyze-peak-hour-retail-export-excel")]
        public async Task<IActionResult> ReportAnalyzePeakHourRetailExportExcel(
            [FromQuery] string topic,
            [FromQuery] DateTime start_date,
            [FromQuery] DateTime end_date,
            CancellationToken cancellation)
        {
            try
            {
                var result = await _mediator.Send(new ReportAnalyzePeakHourRetailExportExcelQueries
                {
                    topic = topic,
                    start_date = start_date,
                    end_date = end_date
                });
                var response = new
                {
                    meta = new
                    {
                        status_code = 0,
                        message = "Thành công"
                    },
                    data = result
                };
                return Ok(response);
            }
            catch (BadRequestException ex)
            {
                var responseError = new ResponseError(
                 message: ex.Message,
                 statusCode: StatusCodes.Status404NotFound,
                 error: "Resource not found"
                 );
                return NotFound(responseError);
            }
            catch (InternalServerErrorException ex)
            {
                var responseError = new ResponseError(
                 message: ex.Message,
                 statusCode: StatusCodes.Status500InternalServerError,
                 error: "Internal server error"
                 );
                return StatusCode(StatusCodes.Status500InternalServerError, responseError);
            }
        }
        #endregion
        #region report Retail behavior
        [SwaggerOperation(Summary = "Báo cáo hành vi khách lẻ ", Description = "1 month, 2 quý")]
        [HttpGet("report-retail-behavior")]
        public async Task<IActionResult> ReportRetailBehavior(
        [FromQuery] int year,
        [FromQuery] int by_month_or_precious,
        CancellationToken cancellation)
        {
            try
            {
                var result = await _mediator.Send(new ReportRetailBehaviorQueries
                {
                    year = year,
                    by_month_or_precious = by_month_or_precious
                });
                return Ok(result);
            }
            catch (BadRequestException ex)
            {
                var responseError = new ResponseError(
                 message: ex.Message,
                 statusCode: StatusCodes.Status404NotFound,
                 error: "Resource not found"
                 );
                return NotFound(responseError);
            }
            catch (InternalServerErrorException ex)
            {
                var responseError = new ResponseError(
                 message: ex.Message,
                 statusCode: StatusCodes.Status500InternalServerError,
                 error: "Internal server error"
                 );
                return StatusCode(StatusCodes.Status500InternalServerError, responseError);
            }
        }

        [SwaggerOperation(Summary = "Báo cáo hành vi khách lẻ (xuất excel)", Description = "1 theo tháng , 2 theo quý")]
        [HttpGet("report-retail-behavior-export-excel")]
        public async Task<IActionResult> ReportRetailBehaviorExortExcel(
            [FromQuery] string topic,
            [FromQuery] int year,
            [FromQuery] int by_month_or_precious,
            CancellationToken cancellation)
        {
            try
            {
                var result = await _mediator.Send(new ReportRetailBehaviorQueriesExportExcel
                {
                    topic = topic,
                    year = year,
                    by_month_or_precious = by_month_or_precious
                });
                var response = new
                {
                    meta = new
                    {
                        status_code = 0,
                        message = "Thành công"
                    },
                    data = result
                };
                return Ok(response);
            }
            catch (BadRequestException ex)
            {
                var responseError = new ResponseError(
                 message: ex.Message,
                 statusCode: StatusCodes.Status404NotFound,
                 error: "Resource not found"
                 );
                return NotFound(responseError);
            }
            catch (InternalServerErrorException ex)
            {
                var responseError = new ResponseError(
                 message: ex.Message,
                 statusCode: StatusCodes.Status500InternalServerError,
                 error: "Internal server error"
                 );
                return StatusCode(StatusCodes.Status500InternalServerError, responseError);
            }
        }
        #endregion
        #region report number product and services last year and this year
        [SwaggerOperation(Summary = "Báo cáo số lượng dịch vụ năm trước và năm này", Description = "")]
        [HttpGet("report-number-prd-svc-thisyear-last-year")]
        public async Task<IActionResult> ReportNumberPrdSvcThisYearLastYear(
        [FromQuery] List<int>? type_prd_svc_ids,
        [FromQuery] int year,
        [FromQuery] int page,
        [FromQuery] int page_limit,
        CancellationToken cancellation)
        {
            try
            {
                var result = await _mediator.Send(new ReportNumberPrdSvcThisYearLastYearQueries
                {
                    type_prd_svc_ids = type_prd_svc_ids,
                    year = year,
                    page = page,
                    page_limit = page_limit
                });
                return Ok(result);
            }
            catch (BadRequestException ex)
            {
                var responseError = new ResponseError(
                 message: ex.Message,
                 statusCode: StatusCodes.Status404NotFound,
                 error: "Resource not found"
                 );
                return NotFound(responseError);
            }
            catch (InternalServerErrorException ex)
            {
                var responseError = new ResponseError(
                 message: ex.Message,
                 statusCode: StatusCodes.Status500InternalServerError,
                 error: "Internal server error"
                 );
                return StatusCode(StatusCodes.Status500InternalServerError, responseError);
            }
        }

        [SwaggerOperation(Summary = "Báo cáo số lượng sản phẩm dịch vụ năm trước và năm này (xuất excel)", Description = "1 theo tháng , 2 theo quý")]
        [HttpGet("report-number-prd-svc-thisyear-last-year-export-excel")]
        public async Task<IActionResult> ReportNumberProductServiceThisYearLastYear(
            [FromQuery] string topic,
            [FromQuery] List<int>? type_prd_svc_ids,
            [FromQuery] int year,
            CancellationToken cancellation)
        {
            try
            {
                var result = await _mediator.Send(new ReportNumberPrdSvcThisYearLastYearExportExcelQueries
                {
                    topic = topic,
                    type_prd_svc_ids = type_prd_svc_ids,
                    year = year,
                });
                var response = new
                {
                    meta = new
                    {
                        status_code = 0,
                        message = "Thành công"
                    },
                    data = result
                };
                return Ok(response);
            }
            catch (BadRequestException ex)
            {
                var responseError = new ResponseError(
                 message: ex.Message,
                 statusCode: StatusCodes.Status404NotFound,
                 error: "Resource not found"
                 );
                return NotFound(responseError);
            }
            catch (InternalServerErrorException ex)
            {
                var responseError = new ResponseError(
                 message: ex.Message,
                 statusCode: StatusCodes.Status500InternalServerError,
                 error: "Internal server error"
                 );
                return StatusCode(StatusCodes.Status500InternalServerError, responseError);
            }
        }
        #endregion
        #region report number member buy course
        [SwaggerOperation(Summary = "Báo cáo số lượng thành viên mua khoá học", Description = "1 là tháng 2 là quý")]
        [HttpGet("report-number-member-buy-course")]
        public async Task<IActionResult> ReportNumberMemberBuyCourse(
        [FromQuery] int year,
        CancellationToken cancellation)
        {
            try
            {
                var result = await _mediator.Send(new ReportNumberMemberBuyCourseQueries
                {
                    year = year,
                });
                return Ok(result);
            }
            catch (BadRequestException ex)
            {
                var responseError = new ResponseError(
                 message: ex.Message,
                 statusCode: StatusCodes.Status404NotFound,
                 error: "Resource not found"
                 );
                return NotFound(responseError);
            }
            catch (InternalServerErrorException ex)
            {
                var responseError = new ResponseError(
                 message: ex.Message,
                 statusCode: StatusCodes.Status500InternalServerError,
                 error: "Internal server error"
                 );
                return StatusCode(StatusCodes.Status500InternalServerError, responseError);
            }
        }

        [SwaggerOperation(Summary = "xuất excel Báo cáo thành viên member mua khoá học", Description = "")]
        [HttpGet("report-number-member-buy-course-export-excel")]
        public async Task<IActionResult> ReportCustomerComebackExportExcel(
            [FromQuery] string topic,
            [FromQuery] int year,
            CancellationToken cancellation)
        {
            try
            {
                var result = await _mediator.Send(new ReportNumberMemberBuyCourseExportExcelQueries
                {
                    topic = topic,
                    year = year,
                });
                var response = new
                {
                    meta = new
                    {
                        status_code = 0,
                        message = "Thành công"
                    },
                    data = result
                };
                return Ok(response);
            }
            catch (BadRequestException ex)
            {
                var responseError = new ResponseError(
                 message: ex.Message,
                 statusCode: StatusCodes.Status404NotFound,
                 error: "Resource not found"
                 );
                return NotFound(responseError);
            }
            catch (InternalServerErrorException ex)
            {
                var responseError = new ResponseError(
                 message: ex.Message,
                 statusCode: StatusCodes.Status500InternalServerError,
                 error: "Internal server error"
                 );
                return StatusCode(StatusCodes.Status500InternalServerError, responseError);
            }
        }
        [SwaggerOperation(Summary = "Báo cáo số lượng thành viên mua khoá học truy xuất ngược", Description = "trường action 1 là member mua khoá học 2 là học viên trở thành member")]
        [HttpGet("report-number-member-buy-course-reversion")]
        public async Task<IActionResult> ReportNumberMemberBuyCourseReversion(
            [FromQuery] string by_month,
            [FromQuery] int action, // 1 là member mua khoá học 2 là học viên trở thành member
            [FromQuery] int page,
            [FromQuery] int page_limit,
        CancellationToken cancellation)
        {
            try
            {
                var result = await _mediator.Send(new ReportNumberMemberBuyCourseReverseQueries
                {
                    by_month = by_month,
                    action = action,
                    page = page,
                    page_limit = page_limit
                });
                return Ok(result);
            }
            catch (BadRequestException ex)
            {
                var responseError = new ResponseError(
                 message: ex.Message,
                 statusCode: StatusCodes.Status404NotFound,
                 error: "Resource not found"
                 );
                return NotFound(responseError);
            }
            catch (InternalServerErrorException ex)
            {
                var responseError = new ResponseError(
                 message: ex.Message,
                 statusCode: StatusCodes.Status500InternalServerError,
                 error: "Internal server error"
                 );
                return StatusCode(StatusCodes.Status500InternalServerError, responseError);
            }
        }
        #endregion
        #region report segment member by value
        [SwaggerOperation(Summary = "Báo cáo phân khúc thành viên theo giá trị", Description = "Lọc các member có tổng chi tiêu ≥ level_spending")]
        [HttpGet("report-segment-member-by-value")]
        public async Task<IActionResult> ReportSegmentMemberByValue(
        [FromQuery] List<int>? member_ids,
        [FromQuery] string? member_name,
        [FromQuery] decimal? level_spending,
        [FromQuery] DateTime start_date,
        [FromQuery] DateTime end_date,
        [FromQuery] int page,
        [FromQuery] int page_limit,
        CancellationToken cancellation)
        {
            try
            {
                var result = await _mediator.Send(new ReportSegmentMemberByValueQueries
                {
                    member_ids = member_ids,
                    member_name = member_name,
                    level_spending = level_spending,
                    start_date = start_date,
                    end_date = end_date,
                    page = page,
                    page_limit = page_limit
                });
                return Ok(result);
            }
            catch (BadRequestException ex)
            {
                var responseError = new ResponseError(
                 message: ex.Message,
                 statusCode: StatusCodes.Status404NotFound,
                 error: "Resource not found"
                 );
                return NotFound(responseError);
            }
            catch (InternalServerErrorException ex)
            {
                var responseError = new ResponseError(
                 message: ex.Message,
                 statusCode: StatusCodes.Status500InternalServerError,
                 error: "Internal server error"
                 );
                return StatusCode(StatusCodes.Status500InternalServerError, responseError);
            }
        }

        [SwaggerOperation(Summary = "Báo cáo phân khúc thành viên theo giá trị xuất excel", Description = "Lọc các member có tổng chi tiêu ≥ level_spending")]
        [HttpGet("report-segment-member-by-value-export-excel")]
        public async Task<IActionResult> ReportSegmentMemberByValueExportExcel(
        [FromQuery] string topic,
        [FromQuery] List<int>? member_ids,
        [FromQuery] string? member_name,
        [FromQuery] decimal? level_spending,
        [FromQuery] DateTime start_date,
        [FromQuery] DateTime end_date,
        CancellationToken cancellation)
        {
            try
            {
                var result = await _mediator.Send(new ReportSegmentMemberByValueExportExcelQueries
                {
                    topic = topic,
                    member_ids = member_ids,
                    level_spending = level_spending,
                    start_date = start_date,
                    end_date = end_date,
                });
                var response = new
                {
                    meta = new
                    {
                        status_code = 0,
                        message = "Thành công"
                    },
                    data = result
                };
                return Ok(response);
            }
            catch (BadRequestException ex)
            {
                var responseError = new ResponseError(
                 message: ex.Message,
                 statusCode: StatusCodes.Status404NotFound,
                 error: "Resource not found"
                 );
                return NotFound(responseError);
            }
            catch (InternalServerErrorException ex)
            {
                var responseError = new ResponseError(
                 message: ex.Message,
                 statusCode: StatusCodes.Status500InternalServerError,
                 error: "Internal server error"
                 );
                return StatusCode(StatusCodes.Status500InternalServerError, responseError);
            }
        }

        #endregion

        #region report service customer odd
        [SwaggerOperation(Summary = "Báo cáo hiệu suất lesson từng hlv", Description = "1 theo tháng , 2 là theo quý")]
        [HttpGet("report-efficiency-lesson-each-hlv")]
        public async Task<IActionResult> ReportEfficiencyLessonEachHlv(
            [FromQuery] int year,
            [FromQuery] int by_month_or_precious, // 1 là theo tháng | 2 là theo quý,
            [FromQuery] List<int> employee_ids,
            [FromQuery] int page,
            [FromQuery] int page_limit,
            CancellationToken cancellation)
        {
            try
            {
                var result = await _mediator.Send(new ReportEfficiencyLessonEachHlvQueries
                {
                    employeee_ids = employee_ids,
                    year = year,
                    by_month_or_precious = by_month_or_precious,
                    page = page,
                    page_limit = page_limit
                });
                return Ok(result);
            }
            catch (BadRequestException ex)
            {
                var responseError = new ResponseError(
                 message: ex.Message,
                 statusCode: StatusCodes.Status404NotFound,
                 error: "Resource not found"
                 );
                return NotFound(responseError);
            }
            catch (InternalServerErrorException ex)
            {
                var responseError = new ResponseError(
                 message: ex.Message,
                 statusCode: StatusCodes.Status500InternalServerError,
                 error: "Internal server error"
                 );
                return StatusCode(StatusCodes.Status500InternalServerError, responseError);
            }
        }

        [SwaggerOperation(Summary = "xuất excel Báo cáo dịch vụ khách hàng lẻ", Description = "1 theo tháng , 2 là theo quý")]
        [HttpGet("report-efficiency-lesson-each-hlv-export-excel")]
        public async Task<IActionResult> ReportEfficiencyLessonEachHlvExportExcel(
            [FromQuery] string topic,
            [FromQuery] int year,
            [FromQuery] int by_month_or_precious, // 1 là theo tháng | 2 là theo quý,
            [FromQuery] List<int> employee_ids,
            CancellationToken cancellation)
        {
            try
            {
                var result = await _mediator.Send(new ReportEfficiencyLessonEachHlvExportExcelQueries
                {
                    topic = topic,
                    employee_ids = employee_ids,
                    year = year,
                    by_month_or_precious = by_month_or_precious
                });
                var response = new
                {
                    meta = new
                    {
                        status_code = 0,
                        message = "Thành công"
                    },
                    data = result
                };
                return Ok(response);
            }
            catch (BadRequestException ex)
            {
                var responseError = new ResponseError(
                 message: ex.Message,
                 statusCode: StatusCodes.Status404NotFound,
                 error: "Resource not found"
                 );
                return NotFound(responseError);
            }
            catch (InternalServerErrorException ex)
            {
                var responseError = new ResponseError(
                 message: ex.Message,
                 statusCode: StatusCodes.Status500InternalServerError,
                 error: "Internal server error"
                 );
                return StatusCode(StatusCodes.Status500InternalServerError, responseError);
            }
        }
        #endregion
        #region report type member and senior member
        [SwaggerOperation(Summary = "Báo cáo loại member và thêm niên member", Description = "1 theo tháng , 2 là theo quý")]
        [HttpGet("report-type_member_and_senior_member")]
        public async Task<IActionResult> ReportTypeMemberAndSeniorMember(
            [FromQuery] int year,
            [FromQuery] int by_month_or_precious, // 1 là theo tháng | 2 là theo quý,
            [FromQuery] decimal? from_type_member,
            [FromQuery] decimal? to_type_member,
            [FromQuery] decimal? from_number_year_continue_is_member,
            [FromQuery] decimal? to_number_year_continue_is_member,
            [FromQuery] int page,
            [FromQuery] int page_limit,
            CancellationToken cancellation)
        {
            try
            {
                var result = await _mediator.Send(new ReportTypeMemberAndSeniorMemberQueries
                {
                    year = year,
                    by_month_or_precious = by_month_or_precious,
                    from_type_member = from_type_member,
                    to_type_member = to_type_member,
                    from_number_year_continue_is_member = from_number_year_continue_is_member,
                    to_number_year_continue_is_member = to_number_year_continue_is_member,
                    page = page,
                    page_limit = page_limit
                });
                return Ok(result);
            }
            catch (BadRequestException ex)
            {
                var responseError = new ResponseError(
                 message: ex.Message,
                 statusCode: StatusCodes.Status404NotFound,
                 error: "Resource not found"
                 );
                return NotFound(responseError);
            }
            catch (InternalServerErrorException ex)
            {
                var responseError = new ResponseError(
                 message: ex.Message,
                 statusCode: StatusCodes.Status500InternalServerError,
                 error: "Internal server error"
                 );
                return StatusCode(StatusCodes.Status500InternalServerError, responseError);
            }
        }

        [SwaggerOperation(Summary = "xuất excel báo cáo loại và member và thâm niên member", Description = "1 theo tháng , 2 là theo quý")]
        [HttpGet("report-type_member_and_senior_member-export-excel")]
        public async Task<IActionResult> ReportTypeMemberAndSeniorMemberExportExcel(
            [FromQuery] string topic,
            [FromQuery] int year,
            [FromQuery] int by_month_or_precious, // 1 là theo tháng | 2 là theo quý,
            [FromQuery] decimal? from_type_member,
            [FromQuery] decimal? to_type_member,
            [FromQuery] decimal? from_number_year_continue_is_member,
            [FromQuery] decimal? to_number_year_continue_is_member,
            CancellationToken cancellation)
        {
            try
            {
                var result = await _mediator.Send(new ReportTypeMemberAndSeniorMemberExportExcelQueries
                {
                    topic = topic,
                    year = year,
                    by_month_or_precious = by_month_or_precious,
                    from_type_member = from_type_member,
                    to_type_member = to_type_member,
                    from_number_year_continue_is_member = from_number_year_continue_is_member,
                    to_number_year_continue_is_member = to_number_year_continue_is_member
                });
                var response = new
                {
                    meta = new
                    {
                        status_code = 0,
                        message = "Thành công"
                    },
                    data = result
                };
                return Ok(response);
            }
            catch (BadRequestException ex)
            {
                var responseError = new ResponseError(
                 message: ex.Message,
                 statusCode: StatusCodes.Status404NotFound,
                 error: "Resource not found"
                 );
                return NotFound(responseError);
            }
            catch (InternalServerErrorException ex)
            {
                var responseError = new ResponseError(
                 message: ex.Message,
                 statusCode: StatusCodes.Status500InternalServerError,
                 error: "Internal server error"
                 );
                return StatusCode(StatusCodes.Status500InternalServerError, responseError);
            }
        }
        #endregion

        #region report teaching assistant daily schedule
        [SwaggerOperation(
            Summary = "Báo cáo chi tiết lịch học Trợ giảng (Teaching Assistant) theo ngày",
            Description = "Lọc theo ngày, Teaching Assistant, HLV và khoảng số giờ")]
        [HttpGet("report-teaching-assistant-daily-schedule")]
        public async Task<IActionResult> ReportTeachingAssistantDailySchedule(
            [FromQuery] int tenant_id,
            [FromQuery] DateOnly start_date,
            [FromQuery] DateOnly end_date,
            [FromQuery] List<int>? assistant_ids,
            [FromQuery] List<int>? coach_ids,
            [FromQuery] decimal? hours_from,
            [FromQuery] decimal? hours_to,
            [FromQuery] int page = 1,
            [FromQuery] int page_limit = 200,
            CancellationToken cancellation = default)
        {
            try
            {
                var result = await _mediator.Send(new ReportTeachingAssistantDailyScheduleQueries
                {
                    tenant_id = tenant_id,
                    start_date = start_date,
                    end_date = end_date,
                    assistant_ids = assistant_ids,
                    coach_ids = coach_ids,
                    hours_from = hours_from,
                    hours_to = hours_to,
                    page = page,
                    page_limit = page_limit
                }, cancellation);

                return Ok(result);
            }
            catch (BadRequestException ex)
            {
                var responseError = new ResponseError(ex.Message, StatusCodes.Status400BadRequest, "Bad request");
                return BadRequest(responseError);
            }
            catch (InternalServerErrorException ex)
            {
                var responseError = new ResponseError(ex.Message, StatusCodes.Status500InternalServerError, "Internal server error");
                return StatusCode(StatusCodes.Status500InternalServerError, responseError);
            }
        }
        [SwaggerOperation(
            Summary = "Export – Teaching Assistant Daily Schedule",
            Description = "Xuất Excel chi tiết lịch trợ giảng theo ngày")]
        [HttpGet("report-teaching-assistant-daily-schedule-export-excel")]
        public async Task<IActionResult> ExportTeachingAssistantDailySchedule(
            [FromQuery] string topic,
            [FromQuery] DateOnly start_date,
            [FromQuery] DateOnly end_date,
            [FromQuery] List<int>? assistant_ids,
            [FromQuery] List<int>? coach_ids,
            [FromQuery] decimal? hours_from,
            [FromQuery] decimal? hours_to,
            CancellationToken cancellation)
        {
            try
            {
                var result = await _mediator.Send(new ReportTeachingAssistantDailyScheduleExportExcelQueries
                {
                    topic = topic,
                    start_date = start_date,
                    end_date = end_date,
                    assistant_ids = assistant_ids,
                    coach_ids = coach_ids,
                    hours_from = hours_from,
                    hours_to = hours_to
                }, cancellation);

                var response = new
                {
                    meta = new { status_code = 0, message = "Thành công" },
                    data = result
                };
                return Ok(response);
            }
            catch (BadRequestException ex)
            {
                var responseError = new ResponseError(ex.Message, StatusCodes.Status400BadRequest, "Bad request");
                return BadRequest(responseError);
            }
            catch (InternalServerErrorException ex)
            {
                var responseError = new ResponseError(ex.Message, StatusCodes.Status500InternalServerError, "Internal server error");
                return StatusCode(StatusCodes.Status500InternalServerError, responseError);
            }
        }
        #endregion


        #region report kpi
        [SwaggerOperation(Summary = "Báo cáo KPI", Description = "Trả về dữ liệu thống kê KPI có kèm theo điều kiện lọc.")]
        [HttpGet("report-kpi")]
        public async Task<IActionResult> ReportKpi(
            [FromQuery] KpiReportRequestDto request,
            CancellationToken cancellation
        )
        {
            try
            {
                var result = await _mediator.Send(new KpiReportQuery
                {
                    KpiReportRequestDto = request,
                    CancellationToken = cancellation
                });

                return Ok(result);
            }
            catch (BadRequestException ex)
            {
                var responseError = new ResponseError(
                 message: ex.Message,
                 statusCode: StatusCodes.Status404NotFound,
                 error: "Resource not found"
                 );
                return NotFound(responseError);
            }
            catch (InternalServerErrorException ex)
            {
                var responseError = new ResponseError(
                 message: ex.Message,
                 statusCode: StatusCodes.Status500InternalServerError,
                 error: "Internal server error"
                 );
                return StatusCode(StatusCodes.Status500InternalServerError, responseError);
            }
        }

        [SwaggerOperation(Summary = "Xuất excel báo cáo KPI", Description = "Xuất excel báo cáo KPI")]
        [HttpGet("report-kpi-export-excel")]
        public async Task<IActionResult> ReportKpiExportExcel(
            [FromQuery] KpiReportExportExcelRequestDto request,
            CancellationToken cancellation
        )
        {
            try
            {
                var result = await _mediator.Send(new KpiReportExportExcelQuery
                {
                    KpiReportExportExcelRequestDto = request,
                    CancellationToken = cancellation
                });

                return Ok(result);
            }
            catch (BadRequestException ex)
            {
                var responseError = new ResponseError(
                 message: ex.Message,
                 statusCode: StatusCodes.Status404NotFound,
                 error: "Resource not found"
                 );
                return NotFound(responseError);
            }
            catch (InternalServerErrorException ex)
            {
                var responseError = new ResponseError(
                 message: ex.Message,
                 statusCode: StatusCodes.Status500InternalServerError,
                 error: "Internal server error"
                 );
                return StatusCode(StatusCodes.Status500InternalServerError, responseError);
            }
        }

        [SwaggerOperation(Summary = "Chi tiết hội viên mới KPI", Description = "Truy xuất danh sách chi tiết hội viên mới: STT, mã hội viên, tên hội viên, ngày tạo")]
        [HttpGet("report-kpi-new-members-detail")]
        public async Task<IActionResult> ReportKpiNewMembersDetail(
            [FromQuery] KpiNewMembersDetailRequestDto request,
            CancellationToken cancellation
        )
        {
            try
            {
                var result = await _mediator.Send(new KpiNewMembersDetailQuery
                {
                    KpiNewMembersDetailRequestDto = request,
                    CancellationToken = cancellation
                });

                return Ok(result);
            }
            catch (BadRequestException ex)
            {
                var responseError = new ResponseError(
                 message: ex.Message,
                 statusCode: StatusCodes.Status404NotFound,
                 error: "Resource not found"
                 );
                return NotFound(responseError);
            }
            catch (InternalServerErrorException ex)
            {
                var responseError = new ResponseError(
                 message: ex.Message,
                 statusCode: StatusCodes.Status500InternalServerError,
                 error: "Internal server error"
                 );
                return StatusCode(StatusCodes.Status500InternalServerError, responseError);
            }
        }

        [SwaggerOperation(Summary = "Chi tiết hợp đồng KPI", Description = "Truy xuất danh sách chi tiết hợp đồng: STT, mã hợp đồng, ngày tạo, tên khách hàng")]
        [HttpGet("report-kpi-contracts-detail")]
        public async Task<IActionResult> ReportKpiContractsDetail(
            [FromQuery] KpiContractsDetailRequestDto request,
            CancellationToken cancellation
        )
        {
            try
            {
                var result = await _mediator.Send(new KpiContractsDetailQuery
                {
                    KpiContractsDetailRequestDto = request,
                    CancellationToken = cancellation
                });

                return Ok(result);
            }
            catch (BadRequestException ex)
            {
                var responseError = new ResponseError(
                 message: ex.Message,
                 statusCode: StatusCodes.Status404NotFound,
                 error: "Resource not found"
                 );
                return NotFound(responseError);
            }
            catch (InternalServerErrorException ex)
            {
                var responseError = new ResponseError(
                 message: ex.Message,
                 statusCode: StatusCodes.Status500InternalServerError,
                 error: "Internal server error"
                 );
                return StatusCode(StatusCodes.Status500InternalServerError, responseError);
            }
        }

        [SwaggerOperation(Summary = "Chi tiết doanh số KPI", Description = "Truy xuất danh sách chi tiết doanh số: STT, mã hợp đồng, ngày, tên khách hàng, đơn giá")]
        [HttpGet("report-kpi-revenue-detail")]
        public async Task<IActionResult> ReportKpiRevenueDetail(
            [FromQuery] KpiRevenueDetailRequestDto request,
            CancellationToken cancellation
        )
        {
            try
            {
                var result = await _mediator.Send(new KpiRevenueDetailQuery
                {
                    KpiRevenueDetailRequestDto = request,
                    CancellationToken = cancellation
                });

                return Ok(result);
            }
            catch (BadRequestException ex)
            {
                var responseError = new ResponseError(
                 message: ex.Message,
                 statusCode: StatusCodes.Status404NotFound,
                 error: "Resource not found"
                 );
                return NotFound(responseError);
            }
            catch (InternalServerErrorException ex)
            {
                var responseError = new ResponseError(
                 message: ex.Message,
                 statusCode: StatusCodes.Status500InternalServerError,
                 error: "Internal server error"
                 );
                return StatusCode(StatusCodes.Status500InternalServerError, responseError);
            }
        }

        [SwaggerOperation(Summary = "Chi tiết buổi dạy KPI", Description = "Truy xuất danh sách chi tiết buổi dạy: STT, tên học viên, ngày")]
        [HttpGet("report-kpi-teaching-sessions-detail")]
        public async Task<IActionResult> ReportKpiTeachingSessionsDetail(
            [FromQuery] KpiTeachingSessionsDetailRequestDto request,
            CancellationToken cancellation
        )
        {
            try
            {
                var result = await _mediator.Send(new KpiTeachingSessionsDetailQuery
                {
                    KpiTeachingSessionsDetailRequestDto = request,
                    CancellationToken = cancellation
                });

                return Ok(result);
            }
            catch (BadRequestException ex)
            {
                var responseError = new ResponseError(
                 message: ex.Message,
                 statusCode: StatusCodes.Status404NotFound,
                 error: "Resource not found"
                 );
                return NotFound(responseError);
            }
            catch (InternalServerErrorException ex)
            {
                var responseError = new ResponseError(
                 message: ex.Message,
                 statusCode: StatusCodes.Status500InternalServerError,
                 error: "Internal server error"
                 );
                return StatusCode(StatusCodes.Status500InternalServerError, responseError);
            }
        }

        [SwaggerOperation(Summary = "Xuất excel chi tiết hội viên mới KPI", Description = "Truy xuất ngược số lượng hội viên mới: STT, mã hội viên, tên hội viên, ngày tạo")]
        [HttpGet("report-kpi-new-members-detail-export-excel")]
        public async Task<IActionResult> ReportKpiNewMembersDetailExportExcel(
            [FromQuery] KpiNewMembersDetailRequestDto request,
            CancellationToken cancellation
        )
        {
            try
            {
                var result = await _mediator.Send(new KpiNewMembersDetailExportExcelQuery
                {
                    KpiNewMembersDetailRequestDto = request,
                    CancellationToken = cancellation
                });

                return Ok(result);
            }
            catch (BadRequestException ex)
            {
                var responseError = new ResponseError(
                 message: ex.Message,
                 statusCode: StatusCodes.Status404NotFound,
                 error: "Resource not found"
                 );
                return NotFound(responseError);
            }
            catch (InternalServerErrorException ex)
            {
                var responseError = new ResponseError(
                 message: ex.Message,
                 statusCode: StatusCodes.Status500InternalServerError,
                 error: "Internal server error"
                 );
                return StatusCode(StatusCodes.Status500InternalServerError, responseError);
            }
        }

        [SwaggerOperation(Summary = "Xuất excel chi tiết hợp đồng KPI", Description = "Truy xuất ngược số lượng hợp đồng: STT, mã hợp đồng, ngày tạo, tên khách hàng")]
        [HttpGet("report-kpi-contracts-detail-export-excel")]
        public async Task<IActionResult> ReportKpiContractsDetailExportExcel(
            [FromQuery] KpiContractsDetailRequestDto request,
            CancellationToken cancellation
        )
        {
            try
            {
                var result = await _mediator.Send(new KpiContractsDetailExportExcelQuery
                {
                    KpiContractsDetailRequestDto = request,
                    CancellationToken = cancellation
                });

                return Ok(result);
            }
            catch (BadRequestException ex)
            {
                var responseError = new ResponseError(
                 message: ex.Message,
                 statusCode: StatusCodes.Status404NotFound,
                 error: "Resource not found"
                 );
                return NotFound(responseError);
            }
            catch (InternalServerErrorException ex)
            {
                var responseError = new ResponseError(
                 message: ex.Message,
                 statusCode: StatusCodes.Status500InternalServerError,
                 error: "Internal server error"
                 );
                return StatusCode(StatusCodes.Status500InternalServerError, responseError);
            }
        }

        [SwaggerOperation(Summary = "Xuất excel chi tiết doanh số KPI", Description = "Truy xuất ngược doanh số: STT, mã hợp đồng, ngày, tên khách hàng, đơn giá")]
        [HttpGet("report-kpi-revenue-detail-export-excel")]
        public async Task<IActionResult> ReportKpiRevenueDetailExportExcel(
            [FromQuery] KpiRevenueDetailRequestDto request,
            CancellationToken cancellation
        )
        {
            try
            {
                var result = await _mediator.Send(new KpiRevenueDetailExportExcelQuery
                {
                    KpiRevenueDetailRequestDto = request,
                    CancellationToken = cancellation
                });

                return Ok(result);
            }
            catch (BadRequestException ex)
            {
                var responseError = new ResponseError(
                 message: ex.Message,
                 statusCode: StatusCodes.Status404NotFound,
                 error: "Resource not found"
                 );
                return NotFound(responseError);
            }
            catch (InternalServerErrorException ex)
            {
                var responseError = new ResponseError(
                 message: ex.Message,
                 statusCode: StatusCodes.Status500InternalServerError,
                 error: "Internal server error"
                 );
                return StatusCode(StatusCodes.Status500InternalServerError, responseError);
            }
        }

        [SwaggerOperation(Summary = "Xuất excel chi tiết buổi dạy KPI", Description = "Truy xuất ngược số lượng buổi dạy: STT, tên học viên, ngày")]
        [HttpGet("report-kpi-teaching-sessions-detail-export-excel")]
        public async Task<IActionResult> ReportKpiTeachingSessionsDetailExportExcel(
            [FromQuery] KpiTeachingSessionsDetailRequestDto request,
            CancellationToken cancellation
        )
        {
            try
            {
                var result = await _mediator.Send(new KpiTeachingSessionsDetailExportExcelQuery
                {
                    KpiTeachingSessionsDetailRequestDto = request,
                    CancellationToken = cancellation
                });

                return Ok(result);
            }
            catch (BadRequestException ex)
            {
                var responseError = new ResponseError(
                 message: ex.Message,
                 statusCode: StatusCodes.Status404NotFound,
                 error: "Resource not found"
                 );
                return NotFound(responseError);
            }
            catch (InternalServerErrorException ex)
            {
                var responseError = new ResponseError(
                 message: ex.Message,
                 statusCode: StatusCodes.Status500InternalServerError,
                 error: "Internal server error"
                 );
                return StatusCode(StatusCodes.Status500InternalServerError, responseError);
            }
        }
        #endregion
    }

}
