using System.ComponentModel.DataAnnotations;
using Aspnetsda.Validation;

namespace Aspnetsda.Models;

/// <summary>Способ получения заказа. Значения сохраняются в заказе.</summary>
public enum DeliveryMethod
{
    [Display(Name = "Самовывоз из питомника")]
    Pickup = 0,

    [Display(Name = "Доставка по городу")]
    CityDelivery = 1,

    [Display(Name = "Межгородская перевозка")]
    Intercity = 2
}

/// <summary>
/// Поля формы оформления заказа. DataAnnotations проверяются автоматически
/// при model binding: если поле пустое, ModelState.IsValid == false и форма
/// возвращается с сообщениями об ошибках.
/// </summary>
public sealed class CheckoutViewModel
{
    [Required(ErrorMessage = "Напишите, как к вам обращаться")]
    [StringLength(80, MinimumLength = 2, ErrorMessage = "Имя должно быть от 2 до 80 символов")]
    [RegularExpression(@".*\S.*", ErrorMessage = "Имя не может состоять только из пробелов")]
    [Display(Name = "Имя и фамилия")]
    public string CustomerName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Укажите телефон для связи")]
    [RegularExpression(@"^\+?[0-9\s\-()]{10,20}$", ErrorMessage = "Телефон может содержать цифры, пробелы, скобки, дефис и +")]
    [Display(Name = "Телефон")]
    public string Phone { get; set; } = string.Empty;

    [EmailAddress(ErrorMessage = "Похоже, в адресе почты опечатка")]
    [StringLength(120)]
    [Display(Name = "Email")]
    public string? Email { get; set; }

    [Required(ErrorMessage = "Укажите город")]
    [StringLength(80)]
    [RegularExpression(@".*\S.*", ErrorMessage = "Город не может состоять только из пробелов")]
    [Display(Name = "Город")]
    public string City { get; set; } = string.Empty;

    [Required(ErrorMessage = "Укажите адрес или место самовывоза")]
    [StringLength(220, MinimumLength = 5, ErrorMessage = "Адрес должен быть от 5 до 220 символов")]
    [RegularExpression(@".*\S.*", ErrorMessage = "Адрес не может состоять только из пробелов")]
    [Display(Name = "Адрес")]
    public string Address { get; set; } = string.Empty;

    [Display(Name = "Способ получения")]
    public DeliveryMethod DeliveryMethod { get; set; } = DeliveryMethod.Pickup;

    [StringLength(600, ErrorMessage = "Комментарий не длиннее 600 символов")]
    [Display(Name = "Комментарий")]
    public string? Comment { get; set; }

    [MustBeTrue(ErrorMessage = "Подтвердите согласие на обработку данных")]
    public bool Agreement { get; set; }

    /// <summary>Человекочитаемое название способа получения для писем и страниц.</summary>
    public string DeliveryMethodLabel => DeliveryMethod switch
    {
        DeliveryMethod.Pickup => "Самовывоз из питомника",
        DeliveryMethod.CityDelivery => "Доставка по городу",
        DeliveryMethod.Intercity => "Межгородская перевозка",
        _ => "Не указан"
    };
}
