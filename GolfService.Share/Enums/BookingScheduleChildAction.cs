using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json.Serialization;
using System.Threading.Tasks;

namespace GolfService.Share.Enums;
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum BookingScheduleChildAction
{
    cancel,
    restore
}
