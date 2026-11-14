using System.Net;

var sessionService = new UserSessionService();
var handler = new ControllersHandler(sessionService);

var listener = new HttpListener();
listener.Prefixes.Add("http://localhost:5000/");
listener.Start();
Console.WriteLine("Server at http://localhost:5000/");
Console.WriteLine("Try: /auth/login  /user/profile  /auth/logout  /cookie/set");

while (true)
{
    var context = await listener.GetContextAsync();
    await handler.Handle(context);
}
