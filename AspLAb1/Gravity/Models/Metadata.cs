using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using IsbnAttribute = AspLAb1.Models.IsbnAttribute;

namespace AspLAb1.Gravity.Models;

[ModelMetadataType(typeof(BookMetadata))]
public partial class Book { }

public class BookMetadata
{
    [Display(Name = "ID")]
    public int BookId { get; set; }

    [Display(Name = "Tytuł")]
    [Required(ErrorMessage = "Tytuł jest wymagany")]
    [StringLength(400, MinimumLength = 2, ErrorMessage = "Tytuł musi mieć od 2 do 400 znaków")]
    public string? Title { get; set; }

    [Display(Name = "ISBN-13")]
    [Required(ErrorMessage = "ISBN-13 jest wymagany")]
    [Isbn]
    public string? Isbn13 { get; set; }

    [Display(Name = "Język")]
    [Required(ErrorMessage = "Wybierz język")]
    public int? LanguageId { get; set; }

    [Display(Name = "Liczba stron")]
    [Range(1, 20000, ErrorMessage = "Liczba stron musi mieścić się w przedziale 1–20000")]
    public int? NumPages { get; set; }

    [Display(Name = "Data wydania")]
    [DataType(DataType.Date)]
    public DateOnly? PublicationDate { get; set; }

    [Display(Name = "Wydawca")]
    public int? PublisherId { get; set; }

    [Display(Name = "Język")]
    public virtual BookLanguage? Language { get; set; }

    [Display(Name = "Wydawca")]
    public virtual Publisher? Publisher { get; set; }

    [Display(Name = "Autorzy")]
    public virtual ICollection<Author> Authors { get; set; } = new List<Author>();
}

[ModelMetadataType(typeof(AuthorMetadata))]
public partial class Author { }

public class AuthorMetadata
{
    [Display(Name = "ID")]
    public int AuthorId { get; set; }

    [Display(Name = "Autor")]
    [Required(ErrorMessage = "Imię i nazwisko autora jest wymagane")]
    [StringLength(400, MinimumLength = 2, ErrorMessage = "Nazwa autora musi mieć od 2 do 400 znaków")]
    public string? AuthorName { get; set; }

    [Display(Name = "Książki")]
    public virtual ICollection<Book> Books { get; set; } = new List<Book>();
}

[ModelMetadataType(typeof(PublisherMetadata))]
public partial class Publisher { }

public class PublisherMetadata
{
    [Display(Name = "ID")]
    public int PublisherId { get; set; }

    [Display(Name = "Wydawca")]
    [Required(ErrorMessage = "Nazwa wydawcy jest wymagana")]
    [StringLength(400, MinimumLength = 2, ErrorMessage = "Nazwa wydawcy musi mieć od 2 do 400 znaków")]
    public string? PublisherName { get; set; }

    [Display(Name = "Książki")]
    public virtual ICollection<Book> Books { get; set; } = new List<Book>();
}

[ModelMetadataType(typeof(BookLanguageMetadata))]
public partial class BookLanguage { }

public class BookLanguageMetadata
{
    [Display(Name = "ID")]
    public int LanguageId { get; set; }

    [Display(Name = "Kod języka")]
    [Required(ErrorMessage = "Kod języka jest wymagany")]
    [StringLength(10, MinimumLength = 2, ErrorMessage = "Kod języka musi mieć od 2 do 10 znaków")]
    public string? LanguageCode { get; set; }

    [Display(Name = "Nazwa języka")]
    [Required(ErrorMessage = "Nazwa języka jest wymagana")]
    [StringLength(50, MinimumLength = 2, ErrorMessage = "Nazwa języka musi mieć od 2 do 50 znaków")]
    public string? LanguageName { get; set; }

    [Display(Name = "Książki")]
    public virtual ICollection<Book> Books { get; set; } = new List<Book>();
}
