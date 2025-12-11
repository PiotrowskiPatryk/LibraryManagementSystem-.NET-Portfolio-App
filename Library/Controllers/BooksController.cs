using Library.Authorization;
using Library.DTOs;
using Library.Exceptions;
using Library.Extensions;
using Library.Factories;
using Library.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace Library.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class BooksController(IBookService bookService, ILogger<BooksController> logger) : ControllerBase
{
    private readonly ILogger<BooksController> _logger = logger;

    /// <summary>
    /// Get all books (Public endpoint)
    /// </summary>
    [HttpGet]
    [AllowAnonymous]
    [ProducesResponseType(typeof(IEnumerable<BookDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IEnumerable<BookDto>>> GetAllBooks(CancellationToken cancellationToken)
    {
        try
        {
            var books = await bookService.GetAllBooksAsync(cancellationToken);
            return Ok(books);
        }
        catch (OperationCanceledException)
        {
            return StatusCode(499, new { message = "Request cancelled" });
        }
    }

    /// <summary>
    /// Get book by ID (Public endpoint)
    /// </summary>
    [HttpGet("{id}")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(BookDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<BookDto>> GetBookById(int id, CancellationToken cancellationToken)
    {
        try
        {
            var book = await bookService.GetBookByIdAsync(id, cancellationToken);

            if (book == null)
            {
                return NotFound(new { message = "Book not found" });
            }

            return Ok(book);
        }
        catch (OperationCanceledException)
        {
            return StatusCode(499, new { message = "Request cancelled" });
        }
    }

    /// <summary>
    /// Get all instances for a book (Public endpoint)
    /// </summary>
    [HttpGet("{id}/instances")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(IEnumerable<BookInstanceDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IEnumerable<BookInstanceDto>>> GetBookInstances(int id, CancellationToken cancellationToken)
    {
        try
        {
            // Verify book exists
            var book = await bookService.GetBookByIdAsync(id, cancellationToken);
            if (book == null)
            {
                return NotFound(new { message = "Book not found" });
            }

            var instances = await bookService.GetInstancesByBookIdAsync(id, cancellationToken);
            var instanceDtos = BookFactory.CreateInstanceDtos(instances);

            return Ok(instanceDtos);
        }
        catch (OperationCanceledException)
        {
            return StatusCode(499, new { message = "Request cancelled" });
        }
    }

    /// <summary>
    /// Search books by name, genre, or availability (Public endpoint)
    /// </summary>
    [HttpGet("search")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(IEnumerable<BookDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IEnumerable<BookDto>>> SearchBooks(
        [FromQuery] string? name = null,
        [FromQuery] string? genre = null,
        [FromQuery] bool? availableOnly = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var books = await bookService.SearchBooksAsync(name, genre, availableOnly, cancellationToken);
            return Ok(books);
        }
        catch (OperationCanceledException)
        {
            return StatusCode(499, new { message = "Request cancelled" });
        }
    }

    /// <summary>
    /// Create a new book (Librarian/Admin only)
    /// </summary>
    [HttpPost]
    [Authorize(Policy = AuthorizationPolicies.RequireLibrarian)]
    [ProducesResponseType(typeof(BookDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<BookDto>> CreateBook([FromBody] CreateBookDto createBookDto, CancellationToken cancellationToken)
    {
        try
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            var book = await bookService.CreateBookAsync(createBookDto, cancellationToken);

            return CreatedAtAction(nameof(GetBookById), new { id = book.Id }, book);
        }
        catch (OperationCanceledException)
        {
            return StatusCode(499, new { message = "Request cancelled" });
        }
    }

    /// <summary>
    /// Update an existing book (Librarian/Admin only)
    /// </summary>
    [HttpPut("{id}")]
    [Authorize(Policy = AuthorizationPolicies.RequireLibrarian)]
    [ProducesResponseType(typeof(BookDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<BookDto>> UpdateBook(int id, [FromBody] UpdateBookDto updateBookDto, CancellationToken cancellationToken)
    {
        try
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            var book = await bookService.UpdateBookAsync(id, updateBookDto, cancellationToken);

            if (book == null)
            {
                return NotFound(new { message = "Book not found" });
            }

            return Ok(book);
        }
        catch (OperationCanceledException)
        {
            return StatusCode(499, new { message = "Request cancelled" });
        }
    }

    /// <summary>
    /// Soft delete a book (Librarian/Admin only)
    /// </summary>
    [HttpDelete("{id}")]
    [Authorize(Policy = AuthorizationPolicies.RequireLibrarian)]
    [ProducesResponseType(typeof(DeletedBookDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<DeletedBookDto>> SoftDeleteBook(int id, [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] SoftDeleteBookDto? dto = null, CancellationToken cancellationToken = default)
    {
        try
        {
            var result = await bookService.SoftDeleteBookAsync(
                id,
                dto?.DeletionReason ?? "Book removed from catalog",
                cancellationToken);

            return Ok(result);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (OperationCanceledException)
        {
            return StatusCode(499, new { message = "Request cancelled" });
        }
    }

    /// <summary>
    /// Restore a soft-deleted book (Librarian/Admin only)
    /// </summary>
    [HttpPost("{id}/restore")]
    [Authorize(Policy = AuthorizationPolicies.RequireLibrarian)]
    public async Task<ActionResult<BookDto>> RestoreBook(int id, CancellationToken cancellationToken)
    {
        try
        {
            var result = await bookService.RestoreBookAsync(id, cancellationToken);

            if (result == null)
            {
                return NotFound(new { message = "Book not found" });
            }

            return Ok(result);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (OperationCanceledException)
        {
            return StatusCode(499, new { message = "Request cancelled" });
        }
    }

    /// <summary>
    /// Get all deleted books (Librarian/Admin only)
    /// </summary>
    [HttpGet("deleted")]
    [Authorize(Policy = AuthorizationPolicies.RequireLibrarian)]
    public async Task<ActionResult<IEnumerable<DeletedBookDto>>> GetDeletedBooks(CancellationToken cancellationToken)
    {
        try
        {
            var deletedBooks = await bookService.GetDeletedBooksAsync(cancellationToken);
            return Ok(deletedBooks);
        }
        catch (OperationCanceledException)
        {
            return StatusCode(499, new { message = "Request cancelled" });
        }
    }


    // ==========================================
    // SOFT DELETE ENDPOINTS
    // ==========================================

    /// <summary>
    /// Soft delete a book instance (Librarian/Admin only)
    /// </summary>
    [HttpDelete("{bookId}/instances/{instanceId}")]
    [Authorize(Policy = AuthorizationPolicies.RequireLibrarian)]
    public async Task<ActionResult<DeletedBookInstanceDto>> SoftDeleteInstance(
        int bookId,
        int instanceId,
        [FromBody] SoftDeleteInstanceDto dto,
        CancellationToken cancellationToken)
    {
        try
        {
            var instance = await bookService.GetInstanceByIdAsync(instanceId, cancellationToken);

            if (instance == null)
            {
                return NotFound(new { message = "Book instance not found" });
            }

            if (instance.BookId != bookId)
            {
                return NotFound(new { message = "Book instance not found for this book" });
            }

            var result = await bookService.SoftDeleteInstanceAsync(
                instanceId,
                dto.DeletionReason ?? "Instance removed from catalog",
                cancellationToken);

            return Ok(result);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (OperationCanceledException)
        {
            return StatusCode(499, new { message = "Request cancelled" });
        }
    }

    /// <summary>
    /// Restore a soft-deleted book instance (Librarian/Admin only)
    /// </summary>
    [HttpPost("{bookId}/instances/{instanceId}/restore")]
    [Authorize(Policy = AuthorizationPolicies.RequireLibrarian)]
    public async Task<ActionResult<BookInstanceDto>> RestoreInstance(
        int bookId,
        int instanceId,
        CancellationToken cancellationToken)
    {
        try
        {
            var result = await bookService.RestoreInstanceAsync(instanceId, cancellationToken);

            if (result == null)
            {
                return NotFound(new { message = "Book instance not found" });
            }

            if (result.BookId != bookId)
            {
                return NotFound(new { message = "Book instance not found for this book" });
            }

            return Ok(result);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (OperationCanceledException)
        {
            return StatusCode(499, new { message = "Request cancelled" });
        }
    }

    /// <summary>
    /// Get all deleted instances for a book (Librarian/Admin only)
    /// </summary>
    [HttpGet("{bookId}/instances/deleted")]
    [Authorize(Policy = AuthorizationPolicies.RequireLibrarian)]
    public async Task<ActionResult<IEnumerable<DeletedBookInstanceDto>>> GetDeletedInstances(
        int bookId,
        CancellationToken cancellationToken)
    {
        try
        {
            // Verify book exists
            var book = await bookService.GetBookByIdAsync(bookId, cancellationToken);
            if (book == null)
            {
                return NotFound(new { message = "Book not found" });
            }

            var deletedInstances = await bookService.GetDeletedInstancesAsync(bookId, cancellationToken);
            return Ok(deletedInstances);
        }
        catch (OperationCanceledException)
        {
            return StatusCode(499, new { message = "Request cancelled" });
        }
    }

    // ==========================================
    // BOOK INSTANCE ENDPOINTS
    // ==========================================

    /// <summary>
    /// Create a new book instance (Librarian/Admin only)
    /// </summary>
    [HttpPost("{bookId}/instances")]
    [Authorize(Policy = AuthorizationPolicies.RequireLibrarian)]
    public async Task<ActionResult<BookInstanceDto>> CreateInstance(int bookId, [FromBody] CreateInstanceDto createInstanceDto, CancellationToken cancellationToken)
    {
        try
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            var instance = await bookService.CreateInstanceAsync(
                bookId,
                createInstanceDto.InstanceCode,
                cancellationToken);

            var instanceDto = BookFactory.CreateInstanceDto(instance);

            return CreatedAtAction(nameof(GetInstance), new { bookId = bookId, instanceId = instance.Id }, instanceDto);
        }
        catch (ResourceNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (ValidationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (OperationCanceledException)
        {
            return StatusCode(499, new { message = "Request cancelled" });
        }
    }

    /// <summary>
    /// Get instance details (Librarian/Admin only)
    /// </summary>
    [HttpGet("{bookId}/instances/{instanceId}")]
    [Authorize(Policy = AuthorizationPolicies.RequireLibrarian)]
    public async Task<ActionResult<BookInstanceDto>> GetInstance(int bookId, int instanceId, CancellationToken cancellationToken)
    {
        try
        {
            var instance = await bookService.GetInstanceByIdAsync(instanceId, cancellationToken);

            if (instance == null)
            {
                return NotFound(new { message = "Book instance not found" });
            }

            // Verify instance belongs to the specified book
            if (instance.BookId != bookId)
            {
                return NotFound(new { message = "Book instance not found for this book" });
            }

            var instanceDto = BookFactory.CreateInstanceDto(instance);

            return Ok(instanceDto);
        }
        catch (OperationCanceledException)
        {
            return StatusCode(499, new { message = "Request cancelled" });
        }
    }

    /// <summary>
    /// Update instance status (Librarian/Admin only)
    /// </summary>
    [HttpPut("{bookId}/instances/{instanceId}/status")]
    [Authorize(Policy = AuthorizationPolicies.RequireLibrarian)]
    public async Task<ActionResult<BookInstanceDto>> UpdateInstanceStatus(int bookId, int instanceId, [FromBody] UpdateInstanceStatusDto updateStatusDto, CancellationToken cancellationToken)
    {
        try
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            var instance = await bookService.GetInstanceByIdAsync(instanceId, cancellationToken);

            if (instance == null)
            {
                return NotFound(new { message = "Book instance not found" });
            }

            // Verify instance belongs to the specified book
            if (instance.BookId != bookId)
            {
                return NotFound(new { message = "Book instance not found for this book" });
            }

            var updatedInstance = await bookService.UpdateInstanceStatusAsync(
                instanceId,
                updateStatusDto.Status,
                updateStatusDto.Notes,
                cancellationToken);

            var instanceDto = BookFactory.CreateInstanceDto(updatedInstance);

            return Ok(instanceDto);
        }
        catch (InvalidOperationException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (OperationCanceledException)
        {
            return StatusCode(499, new { message = "Request cancelled" });
        }
    }
}
