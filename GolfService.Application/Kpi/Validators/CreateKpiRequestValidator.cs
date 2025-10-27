using FluentValidation;
using GolfService.Application.Kpi.Commands;
using GolfService.Application.Common.Dtos.Kpi.RequestDto;

namespace GolfService.Application.Kpi.Validators;

public class CreateKpiCommandValidator : AbstractValidator<CreateKpiCommand>
{
    public CreateKpiCommandValidator()
    {
        RuleFor(x => x.CreateKpiRequestDto).NotEmpty().WithMessage("request is required");
        RuleFor(x => x.CreateKpiRequestDto.Name).NotEmpty().WithMessage("kpi name is required");
        RuleFor(x => x.CreateKpiRequestDto.EmployeeIds).NotNull().WithMessage("employee list not null").NotEmpty().WithMessage("at least one employee is required");

        RuleFor(x => x.CreateKpiRequestDto)
            .Must(HaveAtLeastOneCriteria)
            .WithMessage("must set at least one criteria (new members, contracts, revenue, or teaching sessions)");

        RuleFor(x => x.CreateKpiRequestDto.NewMembersTotal).GreaterThanOrEqualTo(0).WithMessage("new members must be >= 0");
        RuleFor(x => x.CreateKpiRequestDto.ContractsTotal).GreaterThanOrEqualTo(0).WithMessage("contracts must be >= 0");
        RuleFor(x => x.CreateKpiRequestDto.Revenue).GreaterThanOrEqualTo(0).WithMessage("revenue must be >= 0");
        RuleFor(x => x.CreateKpiRequestDto.TeachingSessionsPerMonth).GreaterThanOrEqualTo(0).WithMessage("teaching sessions must be >= 0");

        RuleFor(x => x.CreateKpiRequestDto.StartDate).NotEmpty().WithMessage("start date is required");
        RuleFor(x => x.CreateKpiRequestDto.EndDate).NotEmpty().WithMessage("end date is required");

        RuleFor(x => x.CreateKpiRequestDto)
            .Must(x => x.StartDate <= x.EndDate)
            .WithMessage("start date must be before or equal to end date")
            .When(x => x.CreateKpiRequestDto.StartDate != default && x.CreateKpiRequestDto.EndDate != default);

        // RuleFor(x => x.CreateKpiRequestDto.Description).MaximumLength(1000).WithMessage("description must not exceed 1000 chars").When(x => !string.IsNullOrEmpty(x.CreateKpiRequestDto.Description));
    }

    private static bool HaveAtLeastOneCriteria(CreateKpiRequestDto dto)
    {
        return dto.NewMembersTotal > 0 || dto.ContractsTotal > 0 || dto.Revenue > 0 || dto.TeachingSessionsPerMonth > 0;
    }
}
