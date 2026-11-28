using ApiDemo.DTOs;
using FluentValidation;

namespace ApiDemo.Validators;

public class RegisterDtoValidator : AbstractValidator<RegisterDto>
{
    public RegisterDtoValidator()
    {
        RuleFor(x => x.FullName)
            .NotEmpty().WithMessage("Họ tên không được để trống.")
            .Length(3, 50).WithMessage("Họ tên phải từ 3 đến 50 ký tự.")
            .Matches(@"^[\p{L}\s]+$").WithMessage("Họ tên chỉ chứa chữ cái và khoảng trắng.");

        RuleFor(x => x.Email)
            .NotEmpty().WithMessage("Email không được để trống.")
            .EmailAddress().WithMessage("Email không hợp lệ.");

        RuleFor(x => x.Password)
            .NotEmpty().WithMessage("Mật khẩu không được để trống.")
            .MinimumLength(6).WithMessage("Mật khẩu phải có ít nhất 6 ký tự.")
            .Matches(@"^(?=.*[a-z])(?=.*[A-Z])(?=.*\d).+$").WithMessage("Mật khẩu phải có ít nhất 1 chữ thường, 1 chữ hoa và 1 số.");

        RuleFor(x => x.Role)
            .Must(role => string.IsNullOrWhiteSpace(role) || role == "Employee" || role == "Manager" || role == "Admin")
            .WithMessage("Vai trò không hợp lệ. Chỉ chấp nhận Employee, Manager, Admin.");
    }
}
