using ApiDemo.DTOs;
using FluentValidation;

namespace ApiDemo.Validators;

public class LeaveRequestDtoValidator : AbstractValidator<LeaveRequestDto>
{
    public LeaveRequestDtoValidator()
    {
        RuleFor(x => x.StartDate)
            .NotEmpty().WithMessage("Ngày bắt đầu không được để trống.")
            .GreaterThanOrEqualTo(DateTime.Today).WithMessage("Ngày bắt đầu không được ở quá khứ.");

        RuleFor(x => x.EndDate)
            .NotEmpty().WithMessage("Ngày kết thúc không được để trống.");

        RuleFor(x => x.Reason)
            .NotEmpty().WithMessage("Lý do nghỉ không được để trống.")
            .MinimumLength(10).WithMessage("Lý do nghỉ phải có ít nhất 10 ký tự.")
            .MaximumLength(500).WithMessage("Lý do nghỉ không được vượt quá 500 ký tự.");

        RuleFor(x => x)
            .Must(x => x.EndDate >= x.StartDate)
            .WithMessage("Ngày kết thúc phải lớn hơn hoặc bằng ngày bắt đầu.");
    }
}
