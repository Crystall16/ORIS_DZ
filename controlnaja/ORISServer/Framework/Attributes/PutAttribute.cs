namespace MyServer.Framework.Attributes;

public class PutAttribute : HttpMethodAttribute
{
    public PutAttribute(string route) : base("PUT", route)
    {
    }
}
