using FluentValidation;
using GolfService.Application.Kpi.Commands;
using GolfService.Application.Common.Dtos.Kpi.RequestDto;

namespace GolfService.Application.Kpi.Validators;

public class UpdateKpiCommandValidator : AbstractValidator<UpdateKpiCommand>
{
    public UpdateKpiCommandValidator()
    {
        RuleFor(x => x.Id).GreaterThan(0).WithMessage("KPI ID must be greater than 0");
        RuleFor(x => x.UpdateKpiRequestDto).NotEmpty().WithMessage("request is required");
        // RuleFor(x => x.UpdateKpiRequestDto.Name).NotEmpty().WithMessage("kpi name is required").MaximumLength(50).WithMessage("must not exceed 50 chars");
        RuleFor(x => x.UpdateKpiRequestDto.EmployeeIds).NotNull().WithMessage("employee list not null").NotEmpty().WithMessage("at least one employee is required");

        RuleFor(x => x.UpdateKpiRequestDto)
            .Must(HaveAtLeastOneCriteria)
            .WithMessage("must set at least one criteria (new members, contracts, revenue, or teaching sessions)");

        RuleFor(x => x.UpdateKpiRequestDto.NewMembersTotal).GreaterThanOrEqualTo(0).WithMessage("new members must be >= 0");
        RuleFor(x => x.UpdateKpiRequestDto.ContractsTotal).GreaterThanOrEqualTo(0).WithMessage("contracts must be >= 0");
        RuleFor(x => x.UpdateKpiRequestDto.Revenue).GreaterThanOrEqualTo(0).WithMessage("revenue must be >= 0");
        RuleFor(x => x.UpdateKpiRequestDto.TeachingSessionsPerMonth).GreaterThanOrEqualTo(0).WithMessage("teaching sessions must be >= 0");

        RuleFor(x => x.UpdateKpiRequestDto.StartDate).NotEmpty().WithMessage("start date is required");
        RuleFor(x => x.UpdateKpiRequestDto.EndDate).NotEmpty().WithMessage("end date is required");

        RuleFor(x => x.UpdateKpiRequestDto)
            .Must(x => x.StartDate <= x.EndDate)
            .WithMessage("end date must be equal to or after start date")
            .When(x => x.UpdateKpiRequestDto.StartDate != default && x.UpdateKpiRequestDto.EndDate != default);

        // RuleFor(x => x.UpdateKpiRequestDto.Description).MaximumLength(1000).WithMessage("description must not exceed 1000 chars").When(x => !string.IsNullOrEmpty(x.UpdateKpiRequestDto.Description));
    }

    private static bool HaveAtLeastOneCriteria(UpdateKpiRequestDto dto)
    {
        return dto.NewMembersTotal > 0 || dto.ContractsTotal > 0 || dto.Revenue > 0 || dto.TeachingSessionsPerMonth > 0;
    }
}