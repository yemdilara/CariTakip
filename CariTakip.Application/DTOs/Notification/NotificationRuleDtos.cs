using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CariTakip.Application.DTOs.Notification
{

    public class CreateNotificationRuleDto
    {
        public string Name { get; set; } = default!;
        public string RuleType { get; set; } = default!;
        public object Conditions { get; set; } = default!;
        public List<string> Recipients { get; set; } = new();
        public bool EmailEnabled { get; set; }
        public bool SmsEnabled { get; set; }
        public bool InAppEnabled { get; set; } = true;
        public string CreatedBy { get; set; } = default!;
    }
}
