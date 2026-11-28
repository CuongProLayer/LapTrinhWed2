using ApiDemo.Models;

namespace ApiDemo.Data
{
    public class AppStore
    {
        public List<User> Users { get; } = new();
        public List<LeaveRequest> LeaveRequests { get; } = new();

        public AppStore()
        {
            Users.Add(new User
            {
                Id = 1,
                FullName = "Administrator",
                Email = "admin@example.com",
                Password = "Admin@123",
                Role = "Admin",
                Department = "Management"
            });
        }
    }
}