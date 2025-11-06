using MongoDB.Bson;
using MongoDB.Driver;
using SocialNetwork.Models;
using SocialNetwork.Services;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace SocialNetwork.DataInitializer
{
    public static class SeedService
    {
        
        public static async Task SeedDataAsync(DatabaseService db, AuthService auth)
        {
            var usersCollection = db.Users;

           
            if (usersCollection.CountDocuments(new BsonDocument()) >= 10)
            {
                Console.WriteLine("База даних MongoDB вже має мінімальну кількість користувачів. Пропуск ініціалізації.");
                return;
            }

            Console.WriteLine("--- Ініціалізація MongoDB: Створення 10 користувачів та 20+ постів ---");

            
            await usersCollection.DeleteManyAsync(new BsonDocument());

            
            var usersToSeed = new List<User>
            {
                new User { FirstName = "Олег", LastName = "Іваненко", Email = "oleg@test.com", Password = "123", Interests = new List<string> { "IT", "Travel" } },
                new User { FirstName = "Марія", LastName = "Петрова", Email = "maria@test.com", Password = "123", Interests = new List<string> { "Cooking", "Art" } },
                new User { FirstName = "Андрій", LastName = "Коваль", Email = "andriy@test.com", Password = "123", Interests = new List<string> { "Sport", "Music" } },
                new User { FirstName = "Наталія", LastName = "Мельник", Email = "nataliia@test.com", Password = "123", Interests = new List<string> { "Books", "History" } },
                new User { FirstName = "Ігор", LastName = "Федоренко", Email = "igor@test.com", Password = "123", Interests = new List<string> { "Cars", "Design" } },
                new User { FirstName = "Тетяна", LastName = "Мороз", Email = "tanya@test.com", Password = "123", Interests = new List<string> { "Movies", "Tech" } },
                new User { FirstName = "Роман", LastName = "Гнатюк", Email = "roman@test.com", Password = "123", Interests = new List<string> { "Fishing", "Nature" } },
                new User { FirstName = "Оксана", LastName = "Лисенко", Email = "oksana@test.com", Password = "123", Interests = new List<string> { "Fashion", "Blogging" } },
                new User { FirstName = "Василь", LastName = "Павленко", Email = "vasyl@test.com", Password = "123", Interests = new List<string> { "Programming", "Games" } },
                new User { FirstName = "Юлія", LastName = "Савченко", Email = "yulia@test.com", Password = "123", Interests = new List<string> { "Yoga", "Healthy" } }
            };

            
            await usersCollection.InsertManyAsync(usersToSeed);

           
            var allUsers = await usersCollection.Find(_ => true).ToListAsync();
            var oleg = allUsers.First(u => u.FirstName == "Олег");
            var maria = allUsers.First(u => u.FirstName == "Марія");

            int postCount = 0;

            
            foreach (var user in allUsers)
            {
               
                for (int i = 1; i <= (user.Id.Length % 3) + 2; i++)
                {
                    var newPost = new Post
                    {
                        PostId = ObjectId.GenerateNewId().ToString(),
                        Content = $"Пост #{i} від {user.FirstName}. Тема: {user.Interests.FirstOrDefault()}.",
                        CreatedAt = DateTime.UtcNow.AddMinutes(-postCount * 5)
                    };

                    
                    if (i == 1 && user.Id != oleg.Id)
                    {
                        newPost.Comments.Add(new Comment { CommentId = ObjectId.GenerateNewId().ToString(), AuthorId = oleg.Id, Content = "Дуже цікаво!" });
                        newPost.Reactions.Add(new Reaction { UserId = maria.Id, Type = "like" });
                    }

                    user.Posts.Add(newPost);
                    postCount++;
                }
                
                await usersCollection.ReplaceOneAsync(u => u.Id == user.Id, user);
            }

            
            if (!oleg.Friends.Contains(maria.Id))
            {
                oleg.Friends.Add(maria.Id);
                maria.Friends.Add(oleg.Id);
                await usersCollection.ReplaceOneAsync(u => u.Id == oleg.Id, oleg);
                await usersCollection.ReplaceOneAsync(u => u.Id == maria.Id, maria);
            }

            Console.WriteLine($"✅ Ініціалізація MongoDB завершена. Створено {allUsers.Count} користувачів та {postCount} постів.");
        }
    }
}