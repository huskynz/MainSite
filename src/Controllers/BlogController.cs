using HuskyNZ.V13.Services;
using Microsoft.AspNetCore.Mvc;

namespace HuskyNZ.V13.Controllers;

/// <summary>The blog. The Old Theme calls it the Pressroom.</summary>
public class BlogController(BlogService blog) : Controller
{
    [Page("/press")]
    public IActionResult Index() => View(blog.GetPosts());

    [Page("/press/{slug}")]
    public IActionResult Post(string slug) => blog.GetPage(slug) is { } page ? View(page) : NotFound();

    // Older versions of the site used /blog, so links to it are still out there.
    [Page("/blog")]
    public IActionResult OldIndex() => RedirectToActionPermanent(nameof(Index));

    [Page("/blog/{slug}")]
    public IActionResult OldPost(string slug) => RedirectToActionPermanent(nameof(Post), new { slug });
}
