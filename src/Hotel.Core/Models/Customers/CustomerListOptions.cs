#nullable enable

using Hotel.Core.Common;

namespace Hotel.Core.Models.Customers;

public class CustomerListOptions : ListOptions
{
    public bool? HasAccount { get; set; }
}
