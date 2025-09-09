using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace TicketBot.Models
{
    public class BotAttempt
    {
        [Key]
        public long BotAttemptId { get; set; }
        
        [Required]
        public long UserId { get; set; }
        
        [Required]
        public long EventId { get; set; }
        
        public long? TicketId { get; set; }
        
        [Required]
        [MaxLength(50)]
        public string AttemptType { get; set; } = string.Empty; // UDP, HTTP, SignalR
        
        [Required]
        [MaxLength(100)]
        public string Method { get; set; } = string.Empty; // AddToCart, JoinGroup, etc.
        
        [Required]
        [MaxLength(50)]
        public string Status { get; set; } = string.Empty; // Success, Failed, Timeout, Error
        
        public int ResponseTimeMs { get; set; }
        
        [MaxLength(1000)]
        public string? RequestData { get; set; } // JSON string of request
        
        [MaxLength(2000)]
        public string? ResponseData { get; set; } // JSON string of response
        
        [MaxLength(500)]
        public string? ErrorMessage { get; set; }
        
        [MaxLength(100)]
        public string? SignalRConnectionId { get; set; }
        
        [MaxLength(100)]
        public string? UdpEndpoint { get; set; }
        
        [MaxLength(200)]
        public string? HttpEndpoint { get; set; }
        
        public DateTime AttemptedAt { get; set; } = DateTime.UtcNow;
        
        // Performance metrics
        public bool WasSuccessful { get; set; } = false;
        
        public int RetryCount { get; set; } = 0;
        
        // Navigation properties
        [ForeignKey("UserId")]
        public virtual User User { get; set; } = null!;
        
        [ForeignKey("EventId")]
        public virtual Event Event { get; set; } = null!;
        
        [ForeignKey("TicketId")]
        public virtual Ticket? Ticket { get; set; }
    }
}
