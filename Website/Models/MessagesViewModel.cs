using RoyaClinic.DAL.Models;

namespace RoyaClinic.Website.Models
{
    public class MessagesViewModel
    {
        /// <summary>Empty for a super admin who has not chosen a clinic.</summary>
        public Clinic? Clinic { get; set; }
        public bool EmailReady { get; set; }
        public bool SmsReady { get; set; }
        /// <summary>In the last 30 days.</summary>
        public int Sent { get; set; }
        public int Failed { get; set; }
    }
}
