using System;
using System.Collections.Generic;
using System.Text;

namespace Fitness.Core.Models
{
    public class User
    {

        public int Id { get; set; }
        public string UserName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;

        public string Password { get; set; } = string.Empty;

        public bool IsActive { get; set; } = true;

        public bool IsVerified { get; set; }

        public UserRole Role { get; set; } = UserRole.User;

        public DateTime? LastLogin { get; set; }

        public override string? ToString()
        {
            return $"Id: {Id}| UserName: {UserName}| Email: {Email}| IsActive: {IsActive}| IsVerified: {IsVerified}| Role: {Role}"; 
        } 
    }

    public enum UserRole
    {
        Admin,
        User,
    }   
}
