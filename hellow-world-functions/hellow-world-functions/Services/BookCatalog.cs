using System;
using System.Collections.Generic;
using System.Text;

namespace hellow_world_functions.Services
{
    public record Book(int Id, string Title, string Author, string Genre, bool InStock);
    public static class BookCatalog
    {
        public static readonly IReadOnlyList<Book> Books =
    [
        new(1, "Clean Code", "Robert C. Martin", "Programming", true),
        new(2, "Design Patterns", "Gang of Four", "Programming", true),
        new(3, "The Pragmatic Programmer", "Andrew Hunt", "Programming", false),
        new(4, "Refactoring", "Martin Fowler", "Programming", true),
        new(5, "Dune", "Frank Herbert", "Sci-Fi", true),
        new(6, "Domain-Driven Design", "Eric Evans", "Architecture", true)
    ];
    }
}
