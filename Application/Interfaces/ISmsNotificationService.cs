using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Application.Interfaces
{
    public interface ISmsNotificationService
    {
        Task SendAsync(string toPhoneNumber, string body);
    }
}
