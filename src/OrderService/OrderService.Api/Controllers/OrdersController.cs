using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OrderService.Api.Contracts;
using OrderService.Application;

namespace OrderService.Api.Controllers;

[ApiController]
[Route("api/orders")]
[Authorize]
public sealed class OrdersController(
    CreateOrderHandler handler,
    IAuthorizationService authorizationService) : ControllerBase
{
    [HttpPost]
    [ProducesResponseType(typeof(CreateOrderResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> CreateAsync(
        [FromBody] CreateOrderRequest request,
        CancellationToken cancellationToken)
    {
        if (request.Items is null || request.Items.Count == 0)
        {
            return Problem(
                statusCode: StatusCodes.Status400BadRequest,
                title: "Invalid order request.",
                detail: "At least one order item is required.");
        }

        var authorization = await authorizationService.AuthorizeAsync(
            User,
            request.CustomerId,
            "CreateOrder");

        if (!authorization.Succeeded)
        {
            return Forbid();
        }

        var command = new CreateOrderCommand(
            request.CustomerId,
            request.Items.Select(item => new CreateOrderItemCommand(item.ProductId, item.Quantity)).ToArray());

        try
        {
            var result = await handler.HandleAsync(command, cancellationToken);
            var response = new CreateOrderResponse(result.OrderId, result.OrderStatus.ToString(), result.TotalAmount);
            return Created($"/api/orders/{result.OrderId}", response);
        }
        catch (CreateOrderValidationException exception)
        {
            return Problem(
                statusCode: StatusCodes.Status400BadRequest,
                title: "Invalid order request.",
                detail: exception.Message);
        }
        catch (CustomerNotFoundException)
        {
            return Problem(
                statusCode: StatusCodes.Status404NotFound,
                title: "Customer not found.");
        }
        catch (ProductNotFoundException)
        {
            return Problem(
                statusCode: StatusCodes.Status404NotFound,
                title: "Product not found.");
        }
    }
}
