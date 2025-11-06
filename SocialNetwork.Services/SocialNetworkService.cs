using MongoDB.Driver;
using SocialNetwork.Models;
using SocialNetwork.Neo4jDAL; 
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace SocialNetwork.Services
{
    public class SocialNetworkService
    {
        public readonly IMongoCollection<User> _users;
        private readonly Neo4jUserRepository _neo4jRepo; 
        private DatabaseService db;

        
        public SocialNetworkService(DatabaseService db, Neo4jUserRepository neo4jRepo)
        {
            _users = db.Users;
            _neo4jRepo = neo4jRepo; 
        }

        public SocialNetworkService(DatabaseService db)
        {
            this.db = db;
        }

       
        public async Task AddFriendAsync(User currentUser, User targetUser)
        {
            
            var updateFriend = Builders<User>.Update.AddToSet(u => u.Friends, targetUser.Id);
            await _users.UpdateOneAsync(u => u.Id == currentUser.Id, updateFriend);

            var updateMutual = Builders<User>.Update.AddToSet(u => u.Friends, currentUser.Id);
            await _users.UpdateOneAsync(u => u.Id == targetUser.Id, updateMutual);

           
            await _neo4jRepo.CreateFriendshipAsync(currentUser.Id, targetUser.Id);
        }

        
        public async Task RemoveFriendAsync(string currentUserId, string targetUserId)
        {
            
            var updateFriend = Builders<User>.Update.Pull(u => u.Friends, targetUserId);
            await _users.UpdateOneAsync(u => u.Id == currentUserId, updateFriend);

            var updateMutual = Builders<User>.Update.Pull(u => u.Friends, currentUserId);
            await _users.UpdateOneAsync(u => u.Id == targetUserId, updateMutual);

            
            await _neo4jRepo.DeleteFriendshipAsync(currentUserId, targetUserId);
        }

        public async Task<(bool IsFriend, int Distance)> GetRelationshipInfoAsync(string user1Id, string user2Id)
        {
           
            if (user1Id == user2Id) return (true, 0);

            bool isFriend = await _neo4jRepo.IsFriendAsync(user1Id, user2Id);

            
            int distance = await _neo4jRepo.GetDistanceAsync(user1Id, user2Id);

            return (isFriend, distance);
        }

        public async Task SyncUserNodeOnCreationAsync(User user)
        {
            await _neo4jRepo.CreateUserNodeAsync(user);
        }

        

        public User GetUserById(string id) => _users.Find(u => u.Id == id).FirstOrDefault();
        public List<User> SearchUsers(string query) => _users.Find(u => u.FirstName.Contains(query) || u.LastName.Contains(query)).ToList();

        public void TogglePostReaction(string id1, string id2, object postId, string v)
        {
            throw new NotImplementedException();
        }

        public void AddComment(string id1, string id2, object postId, string v)
        {
            throw new NotImplementedException();
        }

        public object CreatePost(string id, string v)
        {
            throw new NotImplementedException();
        }

        public void AddFriendAsync(string id1, string id2)
        {
            throw new NotImplementedException();
        }
    }
}