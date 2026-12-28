import { Post } from '../api/social.models';

/** Fixtures of the social specs. */
export function testPost(id: string, overrides: Partial<Post> = {}): Post {
  return {
    id,
    author: { userId: 'author', displayName: 'Anna', avatarUrl: null },
    drink: { id: `drink-${id}`, category: 'Wine', name: `Barolo ${id}`, producer: 'Cantina' },
    vintage: 2019,
    score: 92,
    text: 'Buonissimo.',
    place: { id: 'N1', name: 'Enoteca', city: 'Bologna', countryCode: 'IT', latitude: 44.5, longitude: 11.3 },
    tagged: [],
    photoUrl: `/api/v1/posts/${id}/photo`,
    photoWidth: 800,
    photoHeight: 600,
    likeCount: 1,
    commentCount: 0,
    likedByMe: false,
    isMine: false,
    createdAt: '2026-12-01T10:00:00Z',
    ...overrides,
  };
}
