namespace BankingSystem.Api.Common;

// A business rejection decided by the API itself as opposed to one thrown by a stored procedure
public class ApiException : Exception
{
    private readonly int m_statusCode;
    private readonly string m_domain;

    public int StatusCode
    {
        get {return m_statusCode;}
    }

    public string Domain
    {
        get {return m_domain;}
    }

    public ApiException(int statusCode , string domain , string message) 
        : base(message)
    {
        this.m_statusCode = statusCode;
        this.m_domain = domain;
    }
}