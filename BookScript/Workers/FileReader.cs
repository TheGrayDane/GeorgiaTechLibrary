using System.Globalization;
using BookScript.Model;
using CsvHelper;


namespace BookScript.Workers;
//Title,Authors,Description,Category,Publisher,Price Starting With ($),Publish Date (Month),Publish Date (Year)
public class FileReader
{
   
    public List<BookModel>ReadFile(string filePath)
    {
        List<BookModel> bookList = new List<BookModel>();
        using var reader = CsvReader.FromFile(filePath);
        while (reader.Read())
        {
            BookModel bookModel = new BookModel();
            bookModel.Title = reader.GetString(0);
            bookModel.Author = new AuthorModel { Name = reader.GetString(1) };
            bookModel.Description = reader.GetString(2);
            bookModel.Category = new CategoryModel { Name = reader.GetString(3) };
            bookModel.Publisher = new PublisherModel { Name = reader.GetString(4)  };
            bookModel.Price = reader.Parse<decimal>(5);;
            bookModel.PublishMonth = reader.GetString(6) ;
            bookModel.PublishYear = reader.GetString(7) ;
            bookList.Add(bookModel);
        }
        
        return bookList;
    }
}