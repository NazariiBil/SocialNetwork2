using Microsoft.Extensions.DependencyInjection;
using SocialNetwork.Services;
using SocialNetwork.Models;
using SocialNetwork.Neo4jDAL;
using SocialNetwork.DataInitializer;
using System;
using System.Linq;
using System.Threading.Tasks;
using System.Collections.Generic;
using MongoDB.Driver;

class Program
{
    
    private const string Neo4jUri = "bolt://localhost:7687";
    private const string Neo4jUser = "neo4j";
    private const string Neo4jPassword = "mypassword123";
    

    static async Task Main(string[] args)
    {
        Console.OutputEncoding = System.Text.Encoding.UTF8;
        Console.InputEncoding = System.Text.Encoding.UTF8;

        
        var serviceProvider = ConfigureServices();
        var social = serviceProvider.GetRequiredService<SocialNetworkService>();
        var db = serviceProvider.GetRequiredService<DatabaseService>();
        var auth = serviceProvider.GetRequiredService<AuthService>();
        var neo4jRepo = serviceProvider.GetRequiredService<Neo4jUserRepository>();

        
        await SeedService.SeedDataAsync(db, auth); 

        await SyncMongoToNeo4j(db, social, neo4jRepo);

        
        Console.WriteLine("\n=== Social Network (Dual DB: Mongo + Neo4j) ===");

        
        var currentUser = db.Users.Find(u => u.Email == "oleg@test.com").FirstOrDefault();
        var maria = db.Users.Find(u => u.Email == "maria@test.com").FirstOrDefault();

        if (currentUser == null || maria == null)
        {
            Console.WriteLine("\n❌ Помилка: Тестових користувачів не знайдено. Перевірте SeedService.");
            return;
        }

        Console.WriteLine($"\n✅ Сервери готові. Авторизовано як: {currentUser.FirstName} {currentUser.LastName}.");

       
        await TestNeo4jFunctionality(social, db, currentUser, maria);

     
    }

    
    static IServiceProvider ConfigureServices()
    {
        var services = new ServiceCollection();

        
        services.AddSingleton<DatabaseService>();
        services.AddScoped<AuthService>();

        
        services.AddSingleton(new Neo4jDBContext());
        services.AddScoped<Neo4jUserRepository>();

        
        services.AddScoped<SocialNetworkService>();

        return services.BuildServiceProvider();
    }

    
    static async Task SyncMongoToNeo4j(DatabaseService db, SocialNetworkService social, Neo4jUserRepository neo4jRepo)
    {
        Console.WriteLine("\n--- Початкова Синхронізація: MongoDB -> Neo4j ---");

        
        using (var context = new Neo4jDBContext())
        using (var session = context.GetSession())
        {
            await session.ExecuteWriteAsync(async tx => {
                await tx.RunAsync("MATCH (n) DETACH DELETE n");
            });
        }
        var allUsers = db.Users.Find(_ => true).ToList();

       
        foreach (var user in allUsers)
        {
            await neo4jRepo.CreateUserNodeAsync(user);
        }
        Console.WriteLine($"Створено {allUsers.Count} вузлів User Neo4j.");

        
        int relationshipCount = 0;
        foreach (var user in allUsers)
        {
            foreach (var friendId in user.Friends)
            {
                
                await neo4jRepo.CreateFriendshipAsync(user.Id, friendId);
                relationshipCount++;
            }
        }
        Console.WriteLine($"Створено {relationshipCount} початкових зв'язків FRIENDS.");
    }

    
    static async Task TestNeo4jFunctionality(SocialNetworkService social, DatabaseService db, User userA, User userB)
    {
        Console.WriteLine($"\n--- ТЕСТУВАННЯ NEO4J (Вимога 4) ---");

        
        if (!userA.Friends.Contains(userB.Id))
        {
            await social.AddFriendAsync(userA, userB);
            Console.WriteLine($"\n1. Додано зв'язок: {userA.FirstName} -> {userB.FirstName} (FRIENDS).");
        }

        
        var userX = db.Users.Find(u => u.FirstName == "Андрій").FirstOrDefault();
        if (userX != null)
        {
            
            if (!userB.Friends.Contains(userX.Id)) 
            {
                await social.AddFriendAsync(userB, userX);
                Console.WriteLine($"2. Створено ланцюг: {userB.FirstName} -> {userX.FirstName} (для тесту відстані 2).");
            }

            
            var (isFriendX, distanceX) = await social.GetRelationshipInfoAsync(userA.Id, userX.Id);

            Console.WriteLine($"\n--- Результати запитів до Neo4j ---");
            Console.WriteLine($"4a. Олег та Андрій - друзі? (Прямий зв'язок): {(isFriendX ? "✅ Так" : "❌ Ні")}");

            string distanceText = (distanceX == 1) ? "1 (Прямий друг)" :
                                  (distanceX < 99) ? $"{distanceX} ступінь (Спільний друг)" :
                                  "Шлях не знайдено";

            Console.WriteLine($"4b. Соціальна відстань: {distanceText}"); 
        }
    }
}