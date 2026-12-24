using MediatR;
using VocabVault.Application.Features.Vocabulary.Commands;
using VocabVault.Application.Features.Vocabulary.Dtos;
using VocabVault.Application.Interfaces;
using VocabVault.Domain.Aggregates.Vocabulary;
using VocabVault.Domain.Common.Results;
using VocabVault.Domain.Interfaces;

namespace VocabVault.Application.Features.Vocabulary.Handlers;

internal sealed class AddWordFormHandler(IWordRepository words, IUnitOfWork unitOfWork, ICurrentUserService currentUser)
    : IRequestHandler<AddWordFormCommand, Result<WordFormDto>>
{
    public async Task<Result<WordFormDto>> Handle(AddWordFormCommand request, CancellationToken cancellationToken)
    {
        if (currentUser.GetCurrentUserId() is not { } userId) return VocabularyErrors.Unauthenticated;

        var word = await words.GetOwnedAggregateAsync(request.WordId, userId, cancellationToken);
        if (word is null) return VocabularyErrors.WordNotFound;

        // FormText trùng với form khác được phép (vd: read Base/PastSimple/PastParticiple); chỉ Base là duy nhất.
        if (!word.CanUseFormType(request.FormType)) return VocabularyErrors.BaseFormExists;

        var form = word.AddForm(request.FormType, request.FormText, request.Note);
        await unitOfWork.Repository<WordForm>().AddAsync(form, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return VocabularyMappings.ToDto(form);
    }
}

internal sealed class UpdateWordFormHandler(
    IWordRepository words, IUnitOfWork unitOfWork, ICurrentUserService currentUser, IPronunciationAudioLookup audio)
    : IRequestHandler<UpdateWordFormCommand, Result<WordFormDto>>
{
    public async Task<Result<WordFormDto>> Handle(UpdateWordFormCommand request, CancellationToken cancellationToken)
    {
        if (currentUser.GetCurrentUserId() is not { } userId) return VocabularyErrors.Unauthenticated;

        var word = await words.GetOwnedAggregateByFormIdAsync(request.FormId, userId, cancellationToken);
        var form = word?.FindForm(request.FormId);
        if (word is null || form is null) return VocabularyErrors.FormNotFound;

        if (!word.CanUseFormType(request.FormType, form.Id)) return VocabularyErrors.BaseFormExists;

        word.UpdateForm(form.Id, request.FormType, request.FormText, request.Note);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return (await audio.WithSharedAudioAsync([VocabularyMappings.ToDto(form)], cancellationToken)).Single();
    }
}

internal sealed class DeleteWordFormHandler(IWordRepository words, IUnitOfWork unitOfWork, ICurrentUserService currentUser)
    : IRequestHandler<DeleteWordFormCommand, Result<bool>>
{
    public async Task<Result<bool>> Handle(DeleteWordFormCommand request, CancellationToken cancellationToken)
    {
        if (currentUser.GetCurrentUserId() is not { } userId) return VocabularyErrors.Unauthenticated;

        var word = await words.GetOwnedAggregateByFormIdAsync(request.FormId, userId, cancellationToken);
        var form = word?.FindForm(request.FormId);
        if (word is null || form is null) return VocabularyErrors.FormNotFound;

        // Pronunciations của Form bị xóa theo (cascade).
        word.RemoveForm(form.Id);
        unitOfWork.Repository<WordForm>().Remove(form);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return true;
    }
}

internal sealed class AddWordPronunciationHandler(
    IWordRepository words, IUnitOfWork unitOfWork, ICurrentUserService currentUser, IPronunciationAudioLookup audio)
    : IRequestHandler<AddWordPronunciationCommand, Result<WordPronunciationDto>>
{
    public async Task<Result<WordPronunciationDto>> Handle(AddWordPronunciationCommand request, CancellationToken cancellationToken)
    {
        if (currentUser.GetCurrentUserId() is not { } userId) return VocabularyErrors.Unauthenticated;

        var word = await words.GetOwnedAggregateByFormIdAsync(request.FormId, userId, cancellationToken);
        var form = word?.FindForm(request.FormId);
        if (form is null) return VocabularyErrors.FormNotFound;

        var (audioUrl, audioSource) = audio.DiscardSharedAudio(request.AudioUrl, request.AudioSource);
        var pronunciation = form.AddPronunciation(request.Accent, request.Ipa, audioUrl, audioSource);
        await unitOfWork.Repository<WordPronunciation>().AddAsync(pronunciation, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return await audio.WithSharedAudioAsync(VocabularyMappings.ToDto(pronunciation), form.FormText, cancellationToken);
    }
}

internal sealed class UpdateWordPronunciationHandler(
    IWordRepository words, IUnitOfWork unitOfWork, ICurrentUserService currentUser, IPronunciationAudioLookup audio)
    : IRequestHandler<UpdateWordPronunciationCommand, Result<WordPronunciationDto>>
{
    public async Task<Result<WordPronunciationDto>> Handle(UpdateWordPronunciationCommand request, CancellationToken cancellationToken)
    {
        if (currentUser.GetCurrentUserId() is not { } userId) return VocabularyErrors.Unauthenticated;

        var word = await words.GetOwnedAggregateByPronunciationIdAsync(request.PronunciationId, userId, cancellationToken);
        var form = word?.FindFormByPronunciationId(request.PronunciationId);
        var pronunciation = form?.FindPronunciation(request.PronunciationId);
        if (form is null || pronunciation is null) return VocabularyErrors.PronunciationNotFound;

        var (audioUrl, audioSource) = audio.DiscardSharedAudio(request.AudioUrl, request.AudioSource);
        pronunciation.Update(request.Accent, request.Ipa, audioUrl, audioSource);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return await audio.WithSharedAudioAsync(VocabularyMappings.ToDto(pronunciation), form.FormText, cancellationToken);
    }
}

internal sealed class DeleteWordPronunciationHandler(IWordRepository words, IUnitOfWork unitOfWork, ICurrentUserService currentUser)
    : IRequestHandler<DeleteWordPronunciationCommand, Result<bool>>
{
    public async Task<Result<bool>> Handle(DeleteWordPronunciationCommand request, CancellationToken cancellationToken)
    {
        if (currentUser.GetCurrentUserId() is not { } userId) return VocabularyErrors.Unauthenticated;

        var word = await words.GetOwnedAggregateByPronunciationIdAsync(request.PronunciationId, userId, cancellationToken);
        var form = word?.FindFormByPronunciationId(request.PronunciationId);
        var pronunciation = form?.FindPronunciation(request.PronunciationId);
        if (form is null || pronunciation is null) return VocabularyErrors.PronunciationNotFound;

        form.RemovePronunciation(pronunciation.Id);
        unitOfWork.Repository<WordPronunciation>().Remove(pronunciation);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return true;
    }
}
