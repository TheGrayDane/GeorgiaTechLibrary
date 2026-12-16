
using BookScript.Workers;
using BookScript.Model;
 
Console.WriteLine("Hello, World!");

string workingDirectory = Environment.CurrentDirectory;
string projectDirectory = Directory.GetParent(workingDirectory).Parent.Parent.FullName;

var fileReader = new FileReader();
List<BookModel> bookList = fileReader.ReadFile($"{projectDirectory}/CsvFolder/BooksDatasetClean.csv");


List<AuthorModel> authorDestinct = bookList.Where(a => a.Author != null).Select(a => a.Author).ToList();
List<PublisherModel> publisherDestinct = bookList.Where(p => p.Publisher != null).Select(p => p.Publisher).ToList();
List<CategoryModel> categoryDestinct = bookList.Where(c => c.Category != null).Select(c => c.Category).ToList();

var pw = new PostgreSqlWorker();

Console.WriteLine("Bulk Author started");
await pw.BulkInsertAuthors(authorDestinct);

Console.WriteLine("Bulk Publisher started");
await pw.BulkInsertPublishers(publisherDestinct);

Console.WriteLine("Bulk Category started");
await pw.BulkInsertCategories(categoryDestinct);

Console.WriteLine("Bulk Books started");
await pw.BulkInsertBooks(bookList);

Console.WriteLine("Bulk book to Category ref started");
await pw.SetBookCatRef(bookList);