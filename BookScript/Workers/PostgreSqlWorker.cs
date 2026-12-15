using BookScript.Model;
using Npgsql;

namespace BookScript.Workers;

public class PostgreSqlWorker
{
    private string connString = "User ID=book_admin;Password=BookSolenSkinner;Host=localhost;Port=5432;Database=books;";

    public async Task BulkInsertAuthors(List<AuthorModel> authorList)
    {
        List<string> names = new List<string>();

        Console.WriteLine("Fixing Authors name and remove duplicates");
        foreach (var author in authorList)
        {
            var tjek = NameFix(author.Name);
            if (tjek.Length > 100)
                continue;

            if (!names.Contains(tjek))
                names.Add(NameFix(author.Name));
        }

        Console.WriteLine("Bulk Insert Authors");
        await using var conn = new NpgsqlConnection(connString);
        await conn.OpenAsync();
        await using var tx = await conn.BeginTransactionAsync();

        await using var cmd = new NpgsqlCommand("INSERT INTO author (name) VALUES (@name)", conn, tx);
        var p = cmd.Parameters.Add("name", NpgsqlTypes.NpgsqlDbType.Text);

        foreach (var name in names)
        {
            p.Value = name;
            await cmd.ExecuteNonQueryAsync();
        }

        await tx.CommitAsync();
        Console.WriteLine("Bulk Insert Authors done");
    }

    public async Task BulkInsertPublishers(List<PublisherModel> publisherList)
    {
        List<string> publisher = new List<string>();
        Console.WriteLine("Fixing Publisher name and remove duplicates");
        foreach (var pub in publisherList)
        {
            if (pub.Name.Length > 100)
                continue;
            var pu = pub.Name.TrimStart().TrimEnd();
            if (!publisher.Contains(pu))
                publisher.Add(pu);
        }

        Console.WriteLine("Bulk Insert Publishers");
        await using var conn = new NpgsqlConnection(connString);
        await conn.OpenAsync();
        await using var tx = await conn.BeginTransactionAsync();

        await using var cmd = new NpgsqlCommand("INSERT INTO publisher (name) VALUES (@name)", conn, tx);
        var p = cmd.Parameters.Add("name", NpgsqlTypes.NpgsqlDbType.Text);

        foreach (var name in publisher)
        {
            p.Value = name;
            await cmd.ExecuteNonQueryAsync();
        }

        await tx.CommitAsync();
        Console.WriteLine("Bulk Insert Publishers done");
    }

    public async Task BulkInsertCategories(List<CategoryModel> categoryList)
    {
        List<string> category = new List<string>();
        Console.WriteLine("Fixing Category name and remove duplicates");
        foreach (var cat in categoryList)
        {
            if (cat.Name.Length > 100)
                continue;

            if (string.IsNullOrEmpty(cat.Name))
                continue;

            if (cat.Name.Contains(','))
            {
                var splitName = cat.Name.Split(',');
                foreach (var name in splitName)
                {
                    if (string.IsNullOrEmpty(name))
                        continue;

                    var tjek = name.TrimStart().TrimEnd();
                    
                    if (!category.Contains(tjek))
                        category.Add(tjek);
                }

                continue;
            }
            var n = cat.Name.TrimStart().TrimEnd();
            if (!category.Contains(n))
                category.Add(n);
        }

        Console.WriteLine("Bulk Insert Category");
        await using var conn = new NpgsqlConnection(connString);
        await conn.OpenAsync();
        await using var tx = await conn.BeginTransactionAsync();

        await using var cmd = new NpgsqlCommand("INSERT INTO category (name) VALUES (@name)", conn, tx);
        var p = cmd.Parameters.Add("name", NpgsqlTypes.NpgsqlDbType.Text);

        foreach (var name in category)
        {
            p.Value = name;
            await cmd.ExecuteNonQueryAsync();
        }

        await tx.CommitAsync();
        Console.WriteLine("Bulk Insert Category done");
    }

    public async Task BulkInsertBooks(List<BookModel> bookList)
    {
        Dictionary<string, Guid> authorDict = await SetDictionary("author", "name");
        Dictionary<string, Guid> publishDict = await SetDictionary("publisher", "name");

        List<BookModel> booksToInsert = new List<BookModel>();

        Console.WriteLine("Prepare Books");

        foreach (var book in bookList)
        {
            if(book.Description.Length > 250)
                continue;
            
            if(book.Title.Length > 150)
                continue;
            
            var author = NameFix(book.Author.Name);

            if (authorDict.TryGetValue(author, out Guid authorId))
            {
                book.Author.Id = authorId;
                book.Author.Name = author;
            }
            else
                continue;

            if (publishDict.TryGetValue(book.Publisher.Name, out Guid publishId))
            {
                book.Publisher.Id = publishId;
            }
            else
                continue;


            // if (book.Category.Name.Contains(','))
            // {
            //     var splitCategory = book.Category.Name.Split(',');
            //     foreach (var cat in splitCategory)
            //     {
            //         if (string.IsNullOrEmpty(cat))
            //             continue;
            //
            //         if (catDict.TryGetValue(cat, out Guid catId))
            //         {
            //             Console.WriteLine(catId);
            //             Console.WriteLine(cat);
            //             book.Categories.Add(new CategoryModel { Id = catId, Name = cat });
            //         }
            //     }
            // }
            // else
            // {
            //     if (catDict.TryGetValue(book.Category.Name, out Guid catId))
            //     {
            //         book.Categories.Add(new CategoryModel { Id = catId, Name = book.Category.Name });
            //     }
            //     else
            //         continue;
            // }

            if(!booksToInsert.Contains(book))
                booksToInsert.Add(book);
        }
        
        await using var conn = new NpgsqlConnection(connString);
        await conn.OpenAsync();
        await using var tx = await conn.BeginTransactionAsync();

        await using var cmd = new NpgsqlCommand(@"INSERT INTO book (title, author, description, publisher, price, publishmonth, publishyear) VALUES (@title, @author, @description, @publisher, @price, @publishmonth, @publishyear)", conn, tx);
        var title = cmd.Parameters.Add("title", NpgsqlTypes.NpgsqlDbType.Text);
        var aut= cmd.Parameters.Add("author", NpgsqlTypes.NpgsqlDbType.Uuid);
        var des= cmd.Parameters.Add("description", NpgsqlTypes.NpgsqlDbType.Text);
        var pub= cmd.Parameters.Add("publisher", NpgsqlTypes.NpgsqlDbType.Uuid);
        var price= cmd.Parameters.Add("price", NpgsqlTypes.NpgsqlDbType.Numeric);
        var month= cmd.Parameters.Add("publishmonth", NpgsqlTypes.NpgsqlDbType.Text);
        var year= cmd.Parameters.Add("publishyear", NpgsqlTypes.NpgsqlDbType.Text);

        foreach (var b in booksToInsert)
        {
            title.Value = b.Title;
            aut.Value = b.Author.Id;
            des.Value = b.Description;
            pub.Value = b.Publisher.Id;
            price.Value = b.Price;
            month.Value = b.PublishMonth;
            year.Value = b.PublishYear;
            await cmd.ExecuteNonQueryAsync();
        }

        await tx.CommitAsync();
        Console.WriteLine("Bulk Insert Books done");
    }

    public async Task SetBookCatRef(List<BookModel> bookList)
    {
        Dictionary<string, Guid> authorDict = await SetDictionary("author", "name");
        Dictionary<string, Guid> publishDict = await SetDictionary("publisher", "name");
        Dictionary<string, Guid> catDict = await SetDictionary("category", "name");
        Dictionary<string, Guid> bookDict = await SetDictionary("book", "title");
        
        Dictionary<Guid, List<Guid>> bookCatDict = new Dictionary<Guid, List<Guid>>();
        foreach (var book in bookList)
        {
            if(book.Description.Length > 250)
                continue;
            
            if(book.Title.Length > 150)
                continue;
            
            var author = NameFix(book.Author.Name);

            if (authorDict.TryGetValue(author, out Guid authorId))
            {
                book.Author.Id = authorId;
                book.Author.Name = author;
            }
            else
                continue;

            if (publishDict.TryGetValue(book.Publisher.Name, out Guid publishId))
            {
                book.Publisher.Id = publishId;
            }
            else
                continue;

            if (bookDict.TryGetValue(book.Title.TrimStart().TrimEnd(), out Guid bookId))
            {
                List<Guid> bookCat = new List<Guid>();
                if (book.Category.Name.Contains(','))
                {
                    var splitCategory = book.Category.Name.Split(',');
                    foreach (var cat in splitCategory)
                    {
                        if (string.IsNullOrEmpty(cat))
                            continue;
                    
                        if (catDict.TryGetValue(cat.TrimEnd().TrimStart(), out Guid catId))
                        {
                            bookCat.Add(catId);
                        }
                    }
                }

                if (bookCat.Any())
                {
                    if (bookCatDict.TryGetValue(bookId, out List<Guid> bookCatId))
                    {
                        var toAdd = bookCatId.Distinct().Except(bookCatDict[bookId]).ToList();
                        bookCatDict[bookId] = toAdd;
                    }
                    else
                        bookCatDict.Add(bookId, bookCat);
                }
                    
            }
        }
        
        Console.WriteLine("Bulk Insert Book to cat ref");
        await using var conn = new NpgsqlConnection(connString);
        await conn.OpenAsync();
        await using var tx = await conn.BeginTransactionAsync();

        await using var cmd = new NpgsqlCommand("INSERT INTO book_cat_ref (book_id, category_id) VALUES (@bookId, @catId)", conn, tx);
        var b = cmd.Parameters.Add("bookId", NpgsqlTypes.NpgsqlDbType.Uuid);
        var c = cmd.Parameters.Add("catId", NpgsqlTypes.NpgsqlDbType.Uuid);
        
        foreach (var bookCat in bookCatDict)
        {
            foreach (var cat in bookCat.Value)
            {
                b.Value = bookCat.Key;
                c.Value = cat;
                await cmd.ExecuteNonQueryAsync();
            }
        }

        await tx.CommitAsync();
        Console.WriteLine("Bulk Insert book to category ref done");
        
    }
    
    
    private async Task<Dictionary<string, Guid>> SetDictionary(string tableName, string columnName)
    {
        Dictionary<string, Guid> returnDict = new Dictionary<string, Guid>();

        string sql = $@"SELECT id, {columnName} FROM {tableName}";
        await using var dataSource = NpgsqlDataSource.Create(connString);
        await using var cmd = dataSource.CreateCommand(sql);
        await using var reader = await cmd.ExecuteReaderAsync();

        while (await reader.ReadAsync())
        {
            if(!returnDict.ContainsKey(reader.GetString(1)))
                returnDict.Add(reader.GetString(1), reader.GetGuid(0));
        }

        return returnDict;
    }


    private string NameFix(string name)
    {
        if (name.Contains("By "))
            name.Replace("By ", string.Empty);

        if (name.Contains(','))
        {
            var namefix = name.Split(',');
            if (namefix.Length > 1)
                name = $"{namefix[1]} {namefix[0]}";
        }

        return name.TrimStart().TrimEnd();;
    }
}