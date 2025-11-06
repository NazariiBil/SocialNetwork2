using Neo4j.Driver;
using System.Threading.Tasks;
using SocialNetwork.Models; 
using System;
using System.Linq;


namespace SocialNetwork.Neo4jDAL
{
    public class Neo4jUserRepository
    {
        private readonly Neo4jDBContext _context;

        public Neo4jUserRepository(Neo4jDBContext context)
        {
            _context = context;
        }

        
        public async Task CreateUserNodeAsync(User user)
        {
            
            var query = @"
                MERGE (u:User {mongoId: $mongoId}) 
                ON CREATE SET u.username = $username";

            await using var session = _context.GetSession();
            await session.ExecuteWriteAsync(async tx =>
            {
                await tx.RunAsync(query, new { mongoId = user.Id, username = user.Username });
            });
        }

        public async Task DeleteUserNodeAsync(string mongoId)
        {
            
            var query = "MATCH (u:User {mongoId: $mongoId}) DETACH DELETE u";
            await using var session = _context.GetSession();
            await session.ExecuteWriteAsync(async tx => {
                await tx.RunAsync(query, new { mongoId });
            });
        }

        
        public async Task CreateFriendshipAsync(string user1Id, string user2Id)
        {
           
            var query = @"
                MATCH (a:User {mongoId: $user1Id})
                MATCH (b:User {mongoId: $user2Id})
                MERGE (a)-[:FRIENDS]->(b)
                MERGE (b)-[:FRIENDS]->(a)";

            await using var session = _context.GetSession();
            await session.ExecuteWriteAsync(async tx => {
                await tx.RunAsync(query, new { user1Id, user2Id });
            });
        }

        
        public async Task DeleteFriendshipAsync(string user1Id, string user2Id)
        {
            
            var query = @"MATCH (a:User {mongoId: $user1Id})-[r:FRIENDS]-(b:User {mongoId: $user2Id}) DELETE r";
            await using var session = _context.GetSession();
            await session.ExecuteWriteAsync(async tx => {
                await tx.RunAsync(query, new { user1Id, user2Id });
            });
        }

        
        public async Task<bool> IsFriendAsync(string user1Id, string user2Id)
        {
            
            var query = @"
        MATCH (a:User {mongoId: $user1Id})
        MATCH (b:User {mongoId: $user2Id})
        RETURN EXISTS((a)-[:FRIENDS]-(b)) AS connected"; 

            await using var session = _context.GetSession();
            var result = await session.RunAsync(query, new { user1Id, user2Id });
            return await result.SingleAsync(r => r["connected"].As<bool>());
        }

        
        public async Task<int> GetDistanceAsync(string user1Id, string user2Id)
        {
            if (user1Id == user2Id) return 0;

            
            var query = @"
        MATCH (a:User {mongoId: $user1Id}), (b:User {mongoId: $user2Id})
        MATCH p = shortestPath((a)-[:FRIENDS*..4]-(b)) 
        RETURN length(p) AS distance";

            await using var session = _context.GetSession();
            var result = await session.RunAsync(query, new { user1Id, user2Id });

            var records = await result.ToListAsync(); 

            if (records.Count == 0)
                return 99; 

            return records[0]["distance"].As<int>();
        }
    }
}