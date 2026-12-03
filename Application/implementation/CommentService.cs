using Application.Common.BaseModel;
using Application.Contrast.Repositories;
using Application.Contrast.Services;
using Application.DTOs.Comment;
using Catalogue.Domain.Models;
using Catalogue.DomainServiceContract.Service;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;
using Security.Identity;
using System;
using System.Collections.Generic;
using System.ComponentModel.Design;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Application.implementation
{
    public class CommentService : ICommentService
    {
        private readonly ICommentRepository repo;
        private readonly UserManager<ApplicationUser> userManager;
        private readonly ILogger<CommentService> logger;
        private readonly IProductRepository productRepo;
        public CommentService(ICommentRepository repo, ILogger<CommentService> logger, UserManager<ApplicationUser> userManager, IProductRepository productRepo)
        {
            this.repo = repo;
            this.logger = logger;
            this.userManager = userManager;
            this.productRepo = productRepo;

        }

        private Comment MapAddCommentDto(AddCommentDto model, int UserId, int ProductId)
        {
            return new Comment
            {
                ParentCommentId = model.ParentCommentId,
                Content = model.Content,
                ProductId = ProductId,
                UserId = UserId,

            };

        }
        public async Task<OperationResult> AddCommentAsync(AddCommentDto model, int productId, int UserId)
        {
            try
            {
                var user = await userManager.FindByIdAsync(UserId.ToString());
                if (user == null)
                {
                    return OperationResult.ToFail("failed to add comment",
                        new List<string> { "this user does not exist" }
                    , "UserNotExist");

                }
                if (!await productRepo.IsPrductExist(productId))
                {
                    return OperationResult.ToFail("failed to add comment ",
                        new List<string> { "this product does not exist" },
                        "ProductNotExist");
                }
                if (model.ParentCommentId != null)
                {
                    var parent = await repo.Get(model.ParentCommentId.Value);
                    if (parent == null)
                    {
                        return OperationResult.ToFail("failed to add comment",
                            new List<string> { "this parent comment does not exist" },
                            "ParentNotExist");


                    }
                    if (parent.ProductId != productId)
                    {
                        return OperationResult
                            .ToFail("failed to add Comment",
                            new List<string> { "the parent comment does not belong to the target comment " });

                    }
                }
                if (string.IsNullOrWhiteSpace(model.Content))
                {
                    return OperationResult.ToFail("Failed to add comment",
                        new List<string> { "can not add empty comment" },
                        "EmptyComment");

                }
                if (model.Content.Length > 1000)
                {
                    return OperationResult.ToFail(
                        "Failed to add comment",
                        new List<string> { "Comment cannot exceed 1000 characters" },
                        "CommentTooLong");
                }
                var comment = MapAddCommentDto(model, UserId: UserId, ProductId: productId);

                int id = await repo.AddNew(comment);

                return OperationResult.ToSuccess(id, "Comment added");


            }
            catch (Exception ex)
            {
                logger.LogError(ex, "failed to add comment {Content}{UserId}{ProductId}", model.Content, UserId, productId);
                return OperationResult.ToFail("failed to add comment", new List<string> { "an unexpected error occures" });
            }
        }

        public async Task<GenericOperationResult<CommentDto>> GetCommentByIdAsync(int CommentId)
        {
            try
            {
                var comment = await repo.Get(CommentId);
                if (comment == null)
                {
                    return GenericOperationResult<CommentDto>.ToFail(CommentId
                        , "failed to get comment comment"
                        , new List<string> { "this comment does not exist " }
                        , "CommentNotExist"
                            );

                }
                CommentDto dto = new CommentDto
                {
                    CommentId = CommentId,
                    CommentDate = comment.CommentDate,
                    ProductId = comment.ProductId,
                    UpdatedAt = comment.UpdatedAt,
                    UserId = comment.UserId,
                    Content = comment.Content,
                    ParentCommentId = comment.ParentCommentId
                };
                return GenericOperationResult<CommentDto>.ToSuccess("get succeed",
                    dto
                   );

            }
            catch (Exception ex)
            {
                logger.LogError(ex, "faled to get comment {commentId}", CommentId);

                return GenericOperationResult<CommentDto>
                    .ToFail("failed to get comment"
                    , new List<string> { "an unexpected error occurerd" });


            }

        }

        public async Task<GenericOperationResult<List<CommentDto>>> GetCommentByProductIdAsync(int productId)
        {
            try
            {
                var commnetlist = await repo.GetCommentsByProductIdAsync(productId);
                var dtoList = commnetlist.Select(x => new CommentDto
                {
                    CommentDate = x.CommentDate,
                    CommentId = x.CommentId,
                    Content = x.Content,
                    ParentCommentId = x.ParentCommentId,
                    ProductId = x.ProductId,
                    UpdatedAt = x.UpdatedAt,
                    UserId = x.UserId,
                }).ToList();

                return GenericOperationResult<List<CommentDto>>.ToSuccess("get succeed", dtoList);



            }
            catch (Exception ex)
            {
                logger.LogError(ex,
     "Failed to retrieve comments for product {ProductId}",
     productId);

                return GenericOperationResult<List<CommentDto>>.ToFail("failed to get comment list", new List<string>
                {
                    "an unexpected error occured"
                });


            }
        }

        public async Task<OperationResult> RemoveCommentAsync(int CommentId)
        {
            try
            {
                var comment = await repo.Get(CommentId);
                if (comment == null)
                {
                    return OperationResult.ToFail("failed to remove this comment "
                        , new List<string> { "this comment does not exist" }
                        );

                    
                }
                if (await repo.CommentHasChild(CommentId))
                {
                    return OperationResult.ToFail("failed to remove this comment "
                       , new List<string> { "can not remove this comment untill it has sub comment" }
                      );

                }
                 await repo.Remove(CommentId);
                return OperationResult.ToSuccess(CommentId, "comment removed successfully");


            }
            catch (Exception ex) 
            {
                logger.LogError(ex, "failed to remove comment {CommentId}", CommentId);
                return OperationResult.ToFail(CommentId,"failed to remove comment", new List<string> {"an unexepted error occured"});
            
            }
        }

        public async Task<OperationResult> UpdateCommentAsync(UpdateCommentDto model)
        {
            try
            { var comment = await repo.Get(model.CommentId);
                if (comment == null)
                {
                    return OperationResult.ToFail("failed to update comment",
                        new List<string> { "this comment does not exist" });
                    
                }
                comment.Content = model.Content;

                await repo.Update(comment);
                return OperationResult.ToSuccess("comment Updated successfully");

            }
            catch(Exception ex)
            {
                logger.LogError(ex, "failed to update comment {CommentId}", model.CommentId);
                return OperationResult.ToFail(model.CommentId
                    , "failed to update comment"
                    , new List<string> { "an unexepted error occured" });

            }
        }
    }
}
