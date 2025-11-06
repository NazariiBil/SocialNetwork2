using Neo4j.Driver;
using System;

namespace SocialNetwork.Neo4jDAL
{
    
    public class Neo4jDBContext : IDisposable
    {
        
        private const string Neo4jUri = "bolt://localhost:7687";
        private const string Neo4jUser = "neo4j";
        private const string Neo4jPassword = "mypassword123";

        private readonly IDriver _driver;

        public Neo4jDBContext()
        {
            
            _driver = GraphDatabase.Driver(Neo4jUri, AuthTokens.Basic(Neo4jUser, Neo4jPassword));
        }

        public IAsyncSession GetSession()
        {
            
            return _driver.AsyncSession();
        }

        public void Dispose()
        {
           
            _driver?.Dispose();
        }
    }
}