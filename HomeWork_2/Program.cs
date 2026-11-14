using System.Net;
using System.Text;

var listener = new HttpListener();
listener.Prefixes.Add("http://localhost:5000/");
listener.Start();
Console.WriteLine("Server started at http://localhost:5000/");

while (true)
{
    var context = await listener.GetContextAsync();
    var response = context.Response;
    var html = @"
<!DOCTYPE html>
<html>
<head>
    <title>Search Page</title>
    <style>
        body { font-family: Arial; text-align: center; margin-top: 100px; }
        input { padding: 10px; width: 300px; }
        button { padding: 10px 20px; }
    </style>
</head>
<body>
    <h1>Search</h1>
    <form>
        <input type='text' placeholder='Enter query'>
        <button type='submit'>Search</button>
    </form>
</body>
</html>";
    var buffer = Encoding.UTF8.GetBytes(html);
    response.ContentType = "text/html; charset=utf-8";
    response.ContentLength64 = buffer.Length;
    await response.OutputStream.WriteAsync(buffer);
    response.Close();
}
