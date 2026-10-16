namespace alex_project
{
    public class Users
    {
        public string UserId { get; set; }
        public string UserName { get; set; }
        public string Email { get; set; }
        public string PasswordHash { get; set; }
        public string FullName { get; set; }
        public int Phone { get; set; }
        public bool IsAdmin { get; set; }

    }
}
