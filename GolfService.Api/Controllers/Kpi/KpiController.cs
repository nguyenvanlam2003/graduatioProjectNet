using GolfService.Api.Controllers.BaseApi;
using GolfService.Application.Kpi.Commands;
using GolfService.Application.Kpi.Queries;
using GolfService.Application.Common.Dtos.Kpi.RequestDto;
using GolfService.Share.Handler;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Swashbuckle.AspNetCore.Annotations;

namespace GolfService.Api.Controllers.Kpi;

[Route("api/kpi/gym/")]
[ApiController]
public class KpiController : BaseApiController
{
    private readonly IMediator _mediator;
    public KpiController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [SwaggerOperation(Summary = "Thiết lập KPI", Description = "Tạo KPI mới cho nhân viên với các tiêu chí cụ thể")]
    [HttpPost("create-kpi")]
    public async Task<IActionResult> CreateKpi(
        [FromBody] CreateKpiRequestDto request,
        CancellationToken cancellationToken)
    {
        try
        {
            // Log incoming request for debugging
            var tenantHeader = HttpContext.Request.Headers["X-Tenant-Id"].FirstOrDefault();
            Console.WriteLine($"DEBUG: Received X-Tenant-Id header: {tenantHeader}");
            Console.WriteLine($"DEBUG: Request data: {System.Text.Json.JsonSerializer.Serialize(request)}");

            var command = new CreateKpiCommand
            {
                CreateKpiRequestDto = request,
                CancellationToken = cancellationToken
            };

            var result = await _mediator.Send(command, cancellationToken);

            var response = new
            {
                meta = new
                {
                    status = result.Status,
                    message = result.Message,
                    warning = result.Warning
                },
                // data = result,
                // warning = result.Warning
                data = new
                {
                    id = result.Id,
                    employee_ids = result.EmployeeIds
                }
            };

            return Ok(response);
        }
        catch (NotFoundException ex)
        {
            Console.WriteLine($"DEBUG: NotFoundException caught: {ex.Message}");
            var responseError = new ResponseError(
                message: ex.Message,
                statusCode: StatusCodes.Status404NotFound,
                error: "Not found"
            );
            return NotFound(responseError);
        }
        catch (BadRequestException ex)
        {
            Console.WriteLine($"DEBUG: BadRequestException caught: {ex.Message}");
            var responseError = new ResponseError(
                message: ex.Message,
                statusCode: StatusCodes.Status400BadRequest,
                error: "Bad request"
            );
            return BadRequest(responseError);
        }
        catch (InternalServerErrorException ex)
        {
            Console.WriteLine($"DEBUG: InternalServerErrorException caught: {ex.Message}");
            var responseError = new ResponseError(
                message: ex.Message,
                statusCode: StatusCodes.Status500InternalServerError,
                error: "Internal server error"
            );
            return StatusCode(StatusCodes.Status500InternalServerError, responseError);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"DEBUG: Generic Exception caught: {ex.GetType().Name} - {ex.Message}");
            Console.WriteLine($"DEBUG: Stack trace: {ex.StackTrace}");
            var responseError = new ResponseError(
                message: "Có lỗi xảy ra khi tạo KPI",
                statusCode: StatusCodes.Status500InternalServerError,
                error: "Internal server error"
            );
            return StatusCode(StatusCodes.Status500InternalServerError, responseError);
        }
    }

    [SwaggerOperation(Summary = "Chỉnh sửa KPI", Description = "Chỉnh sửa KPI")]
    [HttpPut("update-kpi/{id:int}")]
    public async Task<IActionResult> UpdateKpi(
        [FromRoute] int id,
        [FromBody] UpdateKpiRequestDto request,
        CancellationToken cancellationToken)
    {
        try
        {
            // Log incoming request for debugging
            var tenantHeader = HttpContext.Request.Headers["X-Tenant-Id"].FirstOrDefault();
            Console.WriteLine($"DEBUG: Received X-Tenant-Id header: {tenantHeader}");
            Console.WriteLine($"DEBUG: KPI ID: {id}");
            Console.WriteLine($"DEBUG: Request data: {System.Text.Json.JsonSerializer.Serialize(request)}");

            var command = new UpdateKpiCommand
            {
                Id = id,
                UpdateKpiRequestDto = request,
                CancellationToken = cancellationToken
            };

            var result = await _mediator.Send(command, cancellationToken);

            var response = new
            {
                meta = new
                {
                    status = result.Status,
                    message = result.Message,
                },
                data = new
                {
                    id = result.Id,
                    employee_ids = result.EmployeeIds
                }
            };

            return Ok(response);
        }
        catch (NotFoundException ex)
        {
            Console.WriteLine($"DEBUG: NotFoundException caught: {ex.Message}");
            var responseError = new ResponseError(
                message: ex.Message,
                statusCode: StatusCodes.Status404NotFound,
                error: "Not found"
            );
            return NotFound(responseError);
        }
        catch (BadRequestException ex)
        {
            Console.WriteLine($"DEBUG: BadRequestException caught: {ex.Message}");
            var responseError = new ResponseError(
                message: ex.Message,
                statusCode: StatusCodes.Status400BadRequest,
                error: "Bad request"
            );
            return BadRequest(responseError);
        }
        catch (InternalServerErrorException ex)
        {
            Console.WriteLine($"DEBUG: InternalServerErrorException caught: {ex.Message}");
            var responseError = new ResponseError(
                message: ex.Message,
                statusCode: StatusCodes.Status500InternalServerError,
                error: "Internal server error"
            );
            return StatusCode(StatusCodes.Status500InternalServerError, responseError);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"DEBUG: Generic Exception caught: {ex.GetType().Name} - {ex.Message}");
            Console.WriteLine($"DEBUG: Stack trace: {ex.StackTrace}");
            var responseError = new ResponseError(
                message: "Có lỗi xảy ra khi cập nhật KPI",
                statusCode: StatusCodes.Status500InternalServerError,
                error: "Internal server error"
            );
            return StatusCode(StatusCodes.Status500InternalServerError, responseError);
        }
    }

    [SwaggerOperation(Summary = "Xóa KPI", Description = "Xóa KPI theo ID")]
    [HttpDelete("delete-kpi/{id:int}")]
    public async Task<IActionResult> DeleteKpi(
        [FromRoute] int id,
        CancellationToken cancellationToken)
    {
        try
        {
            // Log incoming request for debugging
            var tenantHeader = HttpContext.Request.Headers["X-Tenant-Id"].FirstOrDefault();
            Console.WriteLine($"DEBUG: Received X-Tenant-Id header: {tenantHeader}");
            Console.WriteLine($"DEBUG: Deleting KPI with ID: {id}");

            var command = new DeleteKpiCommand
            {
                Id = id,
                CancellationToken = cancellationToken
            };

            var result = await _mediator.Send(command, cancellationToken);

            var response = new
            {
                meta = new
                {
                    status = result.Status,
                    message = result.Message
                },
                data = new
                {
                    id = result.Id
                }
            };

            return Ok(response);
        }
        catch (NotFoundException ex)
        {
            Console.WriteLine($"DEBUG: NotFoundException caught: {ex.Message}");
            var responseError = new ResponseError(
                message: ex.Message,
                statusCode: StatusCodes.Status404NotFound,
                error: "Not found"
            );
            return NotFound(responseError);
        }
        catch (BadRequestException ex)
        {
            Console.WriteLine($"DEBUG: BadRequestException caught: {ex.Message}");
            var responseError = new ResponseError(
                message: ex.Message,
                statusCode: StatusCodes.Status400BadRequest,
                error: "Bad request"
            );
            return BadRequest(responseError);
        }
        catch (InternalServerErrorException ex)
        {
            Console.WriteLine($"DEBUG: InternalServerErrorException caught: {ex.Message}");
            var responseError = new ResponseError(
                message: ex.Message,
                statusCode: StatusCodes.Status500InternalServerError,
                error: "Internal server error"
            );
            return StatusCode(StatusCodes.Status500InternalServerError, responseError);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"DEBUG: Generic Exception caught: {ex.GetType().Name} - {ex.Message}");
            Console.WriteLine($"DEBUG: Stack trace: {ex.StackTrace}");
            var responseError = new ResponseError(
                message: "Có lỗi xảy ra khi xóa KPI",
                statusCode: StatusCodes.Status500InternalServerError,
                error: "Internal server error"
            );
            return StatusCode(StatusCodes.Status500InternalServerError, responseError);
        }
    }

    [SwaggerOperation(Summary = "Danh sách KPI", Description = "Lấy danh sách KPI với bộ lọc")]
    [HttpGet("get-kpis")]
    public async Task<IActionResult> GetKpis(
        [FromQuery] GetKpisRequestDto request,
        CancellationToken cancellationToken)
    {
        try
        {
            // Log incoming request for debugging
            var tenantHeader = HttpContext.Request.Headers["X-Tenant-Id"].FirstOrDefault();
            Console.WriteLine($"DEBUG: Received X-Tenant-Id header: {tenantHeader}");
            Console.WriteLine($"DEBUG: Request data: {System.Text.Json.JsonSerializer.Serialize(request)}");

            var query = new GetKpisQuery
            {
                GetKpisRequestDto = request,
                CancellationToken = cancellationToken
            };

            var result = await _mediator.Send(query, cancellationToken);

            var response = new
            {
                meta = new
                {
                    status = "success",
                    message = "Lấy danh sách KPI thành công"
                },
                data = result
            };

            return Ok(response);
        }
        catch (BadRequestException ex)
        {
            Console.WriteLine($"DEBUG: BadRequestException caught: {ex.Message}");
            var responseError = new ResponseError(
                message: ex.Message,
                statusCode: StatusCodes.Status400BadRequest,
                error: "Bad request"
            );
            return BadRequest(responseError);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"DEBUG: Generic Exception caught: {ex.GetType().Name} - {ex.Message}");
            Console.WriteLine($"DEBUG: Stack trace: {ex.StackTrace}");
            var responseError = new ResponseError(
                message: "Có lỗi xảy ra khi lấy danh sách KPI",
                statusCode: StatusCodes.Status500InternalServerError,
                error: "Internal server error"
            );
            return StatusCode(StatusCodes.Status500InternalServerError, responseError);
        }
    }
}
