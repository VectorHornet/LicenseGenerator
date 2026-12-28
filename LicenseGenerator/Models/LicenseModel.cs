using System;
using System.Collections.Generic;
using Newtonsoft.Json;

namespace LicenseGenerator.Models;

public sealed class LicenseModel
{
    public string MachineCode { get; set; } = string.Empty;

    public DateTimeOffset ExpireDate { get; set; }

    [JsonProperty("CustomerName")]
    public string Customer { get; set; } = string.Empty;

    public List<string> Features { get; set; } = new();

    public string LicenseNo { get; set; } = string.Empty;
}
