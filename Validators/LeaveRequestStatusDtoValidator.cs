using ApiDemo.DTOs;
using FluentValidation;

namespace ApiDemo.Validators;

public class LeaveRequestStatusDtoValidator : AbstractValidator<LeaveRequestStatusDto>
{
    public LeaveRequestStatusDtoValidator()
    {
        RuleFor(x => x.Status)
            .NotEmpty().WithMessage("Trạng thái không được để trống.")
            .Must(status => status == "Approved" || status == "Rejected" || status == "Pending" || status == "Cancelled")
            .WithMessage("Trạng thái không hợp lệ.");

        RuleFor(x => x.ApprovedBy)
            .GreaterThan(0).WithMessage("ApprovedBy phải lớn hơn 0.");
    }
}
