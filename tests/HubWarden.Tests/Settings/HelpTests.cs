using HubWarden.Core.Network;
using HubWarden.Presentation.Help;

namespace HubWarden.Tests.Settings;

public sealed class HelpTests
{
    [Fact]
    public void Every_article_has_a_title_and_text()
    {
        Assert.Equal(9, HelpViewModel.Articles.Count);
        Assert.All(HelpViewModel.Articles, a =>
        {
            Assert.False(string.IsNullOrWhiteSpace(a.Title));
            Assert.NotEmpty(a.Paragraphs);
        });
        Assert.Equal(HelpViewModel.Articles.Count, HelpViewModel.Articles.Select(a => a.Title).Distinct().Count());
    }

    [Fact]
    public void Selecting_nothing_falls_back_to_the_first_article()
    {
        var vm = new HelpViewModel { Selected = HelpViewModel.Articles[3] };
        vm.Selected = null!;
        Assert.Same(HelpViewModel.Articles[0], vm.Selected);
    }

    [Fact]
    public void Help_links_point_to_the_project_on_github_only()
    {
        foreach (var uri in new[] { HelpViewModel.ProjectPage, HelpViewModel.ReleaseNotesPage, HelpViewModel.ReportProblemPage })
        {
            Assert.Equal("https", uri.Scheme);
            Assert.Equal("github.com", uri.Host);
            Assert.StartsWith("/Abriel-FR/HubWarden", uri.AbsolutePath, StringComparison.Ordinal);
            Assert.Empty(uri.Query);
        }
    }

    [Fact]
    public void Network_article_matches_the_enforced_site_list()
    {
        var text = string.Join(' ', HelpViewModel.Articles.Single(a => a.Title == "What goes on the network?").Callouts.Select(c => c.Text));
        Assert.Contains("NVD", text, StringComparison.Ordinal);
        Assert.Contains(NetworkPolicy.Domains, d => d.Host == "nvd.nist.gov");
        Assert.Contains(NetworkPolicy.Domains, d => d.Host == "www.cisa.gov");
    }
}
