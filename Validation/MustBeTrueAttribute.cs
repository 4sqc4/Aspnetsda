using System.ComponentModel.DataAnnotations;

namespace Aspnetsda.Validation;

/// <summary>
/// Кастомный атрибут валидации: значение должно быть true.
/// Нужен для чекбокса согласия — стандартного атрибута «обязательно true» нет.
///
/// ASP.NET Core находит этот класс по имени [MustBeTrue] и вызывает IsValid
/// во время проверки ModelState. ErrorMessage приходит из атрибута в модели.
/// </summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter)]
public sealed class MustBeTrueAttribute : ValidationAttribute
{
    protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
    {
        // value приходит как object, поэтому проверяем именно bool.
        if (value is bool boolean && boolean)
        {
            return ValidationResult.Success;
        }

        return new ValidationResult(
            ErrorMessage ?? "Значение должно быть подтверждено.",
            new[] { validationContext.MemberName ?? string.Empty });
    }
}
