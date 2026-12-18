using System;
using System.Collections.Generic;

namespace JobSiteBEAD.Models.DB;

public partial class User
{
    public int Id { get; set; }

    public string UserName { get; set; } = null!;

    public string Pw { get; set; } = null!;

    public string Rank { get; set; } = null!;

    public int? CvId { get; set; }

    public virtual Cv? Cv { get; set; }

    public virtual ICollection<Fav> Favs { get; set; } = new List<Fav>();
}
