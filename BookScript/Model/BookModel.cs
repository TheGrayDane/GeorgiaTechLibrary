namespace BookScript.Model;

public class BookModel
{
    public string Title { get; set; }
    public AuthorModel Author { get; set; }
    public string Description { get; set; }
    public CategoryModel Category { get; set; }
    public List<CategoryModel> Categories { get; set; }
    public PublisherModel Publisher { get; set; }
    public Decimal Price { get; set; }
    public string PublishMonth { get; set; }
    public string PublishYear { get; set; }
}

public class AuthorModel
{
    public Guid Id { get; set; }
    public string Name { get; set; }
}

public class CategoryModel
{
    public Guid Id { get; set; }
    public string Name { get; set; }
}

public class PublisherModel
{
    public Guid Id { get; set; }
    public string Name { get; set; }
}
