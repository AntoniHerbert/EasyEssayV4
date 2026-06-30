import { z } from "zod";

// ==========================================
// ENUMS E TIPOS BASE
// ==========================================
export const ESSAY_TYPES = [
  'argumentative',
  'narrative',
  'descriptive',
  'expository',
  'persuasive',
  'compare_contrast',
  'analytical',
  'reflective',
] as const;

export type EssayType = typeof ESSAY_TYPES[number];

export const essayTypeLabels: Record<EssayType, string> = {
  argumentative: 'Argumentative',
  narrative: 'Narrative',
  descriptive: 'Descriptive',
  expository: 'Expository',
  persuasive: 'Persuasive',
  compare_contrast: 'Compare & Contrast',
  analytical: 'Analytical',
  reflective: 'Reflective',
};

export const reviewCategoriesEnum = z.enum([
  'grammar',
  'style',
  'clarity',
  'structure',
  'content',
  'research'
]);

export type ReviewCategory = z.infer<typeof reviewCategoriesEnum>;

export const exploreContentTypeEnum = z.enum([
  'category_list',
  'essay_topic',
  'quote',
  'template'
]);

export type ExploreContentType = z.infer<typeof exploreContentTypeEnum>;

// ==========================================
// OBJETOS JSON (RUBRICAS, CORREÇÕES, ETC)
// ==========================================
export const rubricCategorySchema = z.object({
  id: z.string().optional(), 
  name: z.string(),
  maxScore: z.number(),
  description: z.string().optional(),
});
export type RubricCategory = z.infer<typeof rubricCategorySchema>;

export const correctionSchema = z.object({
  category: z.string(),
  selectedText: z.string(),
  textStartIndex: z.number(),
  textEndIndex: z.number(),
  comment: z.string(),
});
export type CorrectionObject = z.infer<typeof correctionSchema>;
export type Correction = CorrectionObject; 

export const rubricScoreSchema = z.object({
  categoryName: z.string(),
  score: z.number(),
  maxScore: z.number(),
  feedback: z.string().optional(),
});
export type RubricScore = z.infer<typeof rubricScoreSchema>;

// EXPLORE PAYLOADS
export const categoryItemSchema = z.object({
  name: z.string(),
  maxScore: z.number().min(1).max(200),
});
export type CategoryItem = z.infer<typeof categoryItemSchema>;

export const categoryListPayloadSchema = z.object({
  categories: z.array(categoryItemSchema).min(1),
  essayType: z.enum(ESSAY_TYPES),
});
export type CategoryListPayload = z.infer<typeof categoryListPayloadSchema>;

export const essayTopicPayloadSchema = z.object({
  description: z.string().optional(),
});
export type EssayTopicPayload = z.infer<typeof essayTopicPayloadSchema>;

export const quotePayloadSchema = z.object({
  author: z.string(),
  source: z.string().optional(),
});
export type QuotePayload = z.infer<typeof quotePayloadSchema>;

export const templatePayloadSchema = z.object({
  templateContent: z.string(),
  gapMarkers: z.array(z.object({
    placeholder: z.string(),
    hint: z.string().optional(),
  })),
});
export type TemplatePayload = z.infer<typeof templatePayloadSchema>;

export const explorePayloadSchema = z.union([
  categoryListPayloadSchema,
  essayTopicPayloadSchema,
  quotePayloadSchema,
  templatePayloadSchema,
]);
export type ExplorePayload = z.infer<typeof explorePayloadSchema>;


// ==========================================
// MODELOS DE DADOS (ZOD SCHEMAS)
// ==========================================

// USERS
export const usersSchema = z.object({
  id: z.string(),
  username: z.string(),
  passwordHash: z.string(),
  createdAt: z.coerce.date(),
});
export type User = z.infer<typeof usersSchema>;
export const insertUserSchema = usersSchema.omit({ id: true, createdAt: true });
export type InsertUser = z.infer<typeof insertUserSchema>;

// USER PROFILES
export const userProfilesSchema = z.object({
  id: z.string(),
  userId: z.string(),
  username: z.string().optional(), 
  displayName: z.string(),
  bio: z.string().nullable().optional(),
  avatar: z.string().nullable().optional(),
  totalEssays: z.number(),
  totalWords: z.number(),
  averageScore: z.number(),
  streak: z.number(),
  level: z.number(),
  experience: z.number(),
  joinedAt: z.coerce.date(),
  lastActiveAt: z.coerce.date(),
});
export type UserProfile = z.infer<typeof userProfilesSchema>;
export const insertUserProfileSchema = userProfilesSchema.omit({ id: true, joinedAt: true, lastActiveAt: true });
export type InsertUserProfile = z.infer<typeof insertUserProfileSchema>;
export type UserProfileWithAuth = UserProfile & { username: string };

// ESSAYS
export const essaysSchema = z.object({
  id: z.string(),
  title: z.string(),
  content: z.string(),
  authorId: z.string(),
  authorName: z.string(),
  wordCount: z.number(),
  isPublic: z.boolean(),
  essayType: z.string().nullable().optional(),
  isAnalyzed: z.boolean(),
  rubric: z.array(rubricCategorySchema).nullable().optional(),
  rubricName: z.string().nullable().optional(),
  createdAt: z.coerce.date(),
  updatedAt: z.coerce.date(),
  reviewCount: z.number(),
  averageScore: z.number(),
});
export type Essay = z.infer<typeof essaysSchema>;
export const insertEssaySchema = essaysSchema.omit({ id: true, createdAt: true, updatedAt: true, reviewCount: true, averageScore: true });
export type InsertEssay = z.infer<typeof insertEssaySchema>;

export interface EnrichedEssay extends Essay {
  communityId: string | null;
  communityName: string | null;
  topicTitle: string | null;
  source: "community" | "explore" | null;
}

// ESSAY LIKES
export const essayLikesSchema = z.object({
  id: z.string(),
  essayId: z.string(),
  userId: z.string(),
  createdAt: z.coerce.date(),
});
export type EssayLike = z.infer<typeof essayLikesSchema>;
export const insertEssayLikeSchema = essayLikesSchema.omit({ id: true, createdAt: true });
export type InsertEssayLike = z.infer<typeof insertEssayLikeSchema>;

// INSPIRATIONS
export const inspirationsSchema = z.object({
  id: z.string(),
  title: z.string(),
  author: z.string(),
  content: z.string(),
  category: z.string(),
  type: z.string(),
  source: z.string().nullable().optional(),
  tags: z.array(z.string()).nullable().optional(),
  difficulty: z.string(),
  wordCount: z.number(),
  readTime: z.number(),
  isPublic: z.boolean(),
  createdAt: z.coerce.date(),
  updatedAt: z.coerce.date(),
});
export type Inspiration = z.infer<typeof inspirationsSchema>;
export const insertInspirationSchema = inspirationsSchema.omit({ id: true, createdAt: true, updatedAt: true });
export type InsertInspiration = z.infer<typeof insertInspirationSchema>;

// FRIENDSHIPS
export const friendshipsSchema = z.object({
  id: z.string(),
  requesterId: z.string(),
  addresseeId: z.string(),
  status: z.string(),
  createdAt: z.coerce.date(),
  updatedAt: z.coerce.date(),
});
export type Friendship = z.infer<typeof friendshipsSchema>;
export const insertFriendshipSchema = friendshipsSchema.omit({ id: true, createdAt: true, updatedAt: true });
export type InsertFriendship = z.infer<typeof insertFriendshipSchema>;

// USER MESSAGES
export const userMessagesSchema = z.object({
  id: z.string(),
  fromUserId: z.string(),
  toUserId: z.string(),
  message: z.string(),
  type: z.string(),
  relatedEssayId: z.string().nullable().optional(),
  isRead: z.boolean(),
  createdAt: z.coerce.date(),
});
export type UserMessage = z.infer<typeof userMessagesSchema>;
export const insertUserMessageSchema = userMessagesSchema.omit({ id: true, createdAt: true });
export type InsertUserMessage = z.infer<typeof insertUserMessageSchema>;

// PEER REVIEWS
export const peerReviewsSchema = z.object({
  id: z.string(),
  essayId: z.string(),
  reviewerId: z.string(),
  grammarScore: z.number(),
  styleScore: z.number(),
  clarityScore: z.number(),
  structureScore: z.number(),
  contentScore: z.number(),
  researchScore: z.number(),
  overallScore: z.number(),
  rubricScores: z.array(rubricScoreSchema).nullable().optional(),
  corrections: z.array(correctionSchema),
  reviewComment: z.string().nullable().optional(),
  isSubmitted: z.boolean(),
  createdAt: z.coerce.date(),
  updatedAt: z.coerce.date(),
});
export type PeerReview = z.infer<typeof peerReviewsSchema>;
export const insertPeerReviewSchema = peerReviewsSchema.omit({ id: true, createdAt: true, updatedAt: true });
export type InsertPeerReview = z.infer<typeof insertPeerReviewSchema>;
export type PeerReviewWithProfile = PeerReview & { reviewerName: string | null };

// PEER REVIEW LIKES
export const peerReviewLikesSchema = z.object({
  id: z.string(),
  reviewId: z.string(),
  userId: z.string(),
  createdAt: z.coerce.date(),
});
export type PeerReviewLike = z.infer<typeof peerReviewLikesSchema>;
export const insertPeerReviewLikeSchema = peerReviewLikesSchema.omit({ id: true, createdAt: true });
export type InsertPeerReviewLike = z.infer<typeof insertPeerReviewLikeSchema>;

// COMMUNITIES
export const communitiesSchema = z.object({
  id: z.string(),
  code: z.string(),
  name: z.string(),
  description: z.string().nullable().optional(),
  leaderId: z.string(),
  leaderName: z.string(),
  memberCount: z.number(),
  isPublic: z.boolean(),
  createdAt: z.coerce.date(),
  updatedAt: z.coerce.date(),
});
export type Community = z.infer<typeof communitiesSchema>;
export const insertCommunitySchema = communitiesSchema.omit({ id: true, createdAt: true, updatedAt: true, memberCount: true });
export type InsertCommunity = z.infer<typeof insertCommunitySchema>;

// COMMUNITY MEMBERS
export const communityMembersSchema = z.object({
  id: z.string(),
  communityId: z.string(),
  userId: z.string(),
  username: z.string(),
  role: z.string(),
  joinedAt: z.coerce.date(),
});
export type CommunityMember = z.infer<typeof communityMembersSchema>;
export const insertCommunityMemberSchema = communityMembersSchema.omit({ id: true, joinedAt: true });
export type InsertCommunityMember = z.infer<typeof insertCommunityMemberSchema>;

// COMMUNITY TOPICS
export const communityTopicsSchema = z.object({
  id: z.string(),
  communityId: z.string(),
  title: z.string(),
  description: z.string().nullable().optional(),
  createdById: z.string(),
  createdByName: z.string(),
  deadline: z.coerce.date().nullable().optional(),
  isActive: z.boolean(),
  createdAt: z.coerce.date(),
  updatedAt: z.coerce.date(),
});
export type CommunityTopic = z.infer<typeof communityTopicsSchema>;
export const insertCommunityTopicSchema = communityTopicsSchema.omit({ id: true, createdAt: true, updatedAt: true });
export type InsertCommunityTopic = z.infer<typeof insertCommunityTopicSchema>;

// TOPIC SUBMISSIONS
export const topicSubmissionsSchema = z.object({
  id: z.string(),
  essayId: z.string(),
  userId: z.string(),
  username: z.string(),
  source: z.string(),
  topicId: z.string().nullable().optional(),
  exploreContentId: z.string().nullable().optional(),
  isReviewed: z.boolean(),
  reviewedById: z.string().nullable().optional(),
  reviewedAt: z.coerce.date().nullable().optional(),
  createdAt: z.coerce.date(),
});
export type TopicSubmission = z.infer<typeof topicSubmissionsSchema>;
export const insertTopicSubmissionSchema = topicSubmissionsSchema.omit({ id: true, createdAt: true, isReviewed: true, reviewedById: true, reviewedAt: true });
export type InsertTopicSubmission = z.infer<typeof insertTopicSubmissionSchema>;

// JOIN REQUESTS
export const joinRequestsSchema = z.object({
  id: z.string(),
  communityId: z.string(),
  userId: z.string(),
  username: z.string(),
  status: z.string(),
  createdAt: z.coerce.date(),
  respondedAt: z.coerce.date().nullable().optional(),
  respondedById: z.string().nullable().optional(),
});
export type JoinRequest = z.infer<typeof joinRequestsSchema>;
export const insertJoinRequestSchema = joinRequestsSchema.omit({ id: true, createdAt: true, status: true, respondedAt: true, respondedById: true });
export type InsertJoinRequest = z.infer<typeof insertJoinRequestSchema>;

// EXPLORE ITEMS
export const exploreItemsSchema = z.object({
  id: z.string(),
  type: exploreContentTypeEnum,
  title: z.string(),
  subtitle: z.string().nullable().optional(),
  authorId: z.string(),
  authorName: z.string(),
  payload: explorePayloadSchema,
  likesCount: z.number(),
  savesCount: z.number(),
  isFeatured: z.boolean(),
  createdAt: z.coerce.date(),
  language: z.string().nullable().optional(),
});
export type ExploreItem = z.infer<typeof exploreItemsSchema>;
export const insertExploreItemSchema = exploreItemsSchema.omit({ id: true, createdAt: true, likesCount: true, savesCount: true });
export type InsertExploreItem = z.infer<typeof insertExploreItemSchema>;

// EXPLORE LIKES E SAVES
export const exploreLikesSchema = z.object({
  id: z.string(),
  exploreItemId: z.string(),
  userId: z.string(),
  createdAt: z.coerce.date(),
});
export type ExploreLike = z.infer<typeof exploreLikesSchema>;
export const insertExploreLikeSchema = exploreLikesSchema.omit({ id: true, createdAt: true });
export type InsertExploreLike = z.infer<typeof insertExploreLikeSchema>;

export const exploreSavesSchema = z.object({
  id: z.string(),
  exploreItemId: z.string(),
  userId: z.string(),
  createdAt: z.coerce.date(),
});
export type ExploreSave = z.infer<typeof exploreSavesSchema>;
export const insertExploreSaveSchema = exploreSavesSchema.omit({ id: true, createdAt: true });
export type InsertExploreSave = z.infer<typeof insertExploreSaveSchema>;

// ==========================================
// DTOs PARA FORMULÁRIOS (REACT HOOK FORM)
// ==========================================

export const loginSchema = z.object({
  username: z.string().min(1, "Username is required"),
  password: z.string().min(1, "Password is required"),
});
export type LoginInput = z.infer<typeof loginSchema>;

export const registerSchema = z.object({
  username: z.string().min(1, "Username is required"),
  password: z.string().min(1, "Password is required"),
  displayName: z.string().min(1, "Display name is required"),
  bio: z.string().optional(),
});
export type RegisterInput = z.infer<typeof registerSchema>;

export const createFriendshipSchema = insertFriendshipSchema.omit({ requesterId: true, status: true });
export type CreateFriendshipInput = z.infer<typeof createFriendshipSchema>;

export const updateFriendshipSchema = z.object({
  status: z.enum(["accepted", "rejected"]),
});
export type UpdateFriendshipInput = z.infer<typeof updateFriendshipSchema>;

export const createMessageSchema = insertUserMessageSchema.omit({ fromUserId: true, isRead: true });
export type CreateMessageInput = z.infer<typeof createMessageSchema>;

export const createEssayPayload = insertEssaySchema.omit({ authorId: true, authorName: true });
export type CreateEssayInput = z.infer<typeof createEssayPayload>;

export const createEssayDTO = createEssayPayload;
export const updateEssayDTO = createEssayDTO.partial();
export type UpdateEssayInput = Partial<CreateEssayInput>;

export const createProfileSchema = insertUserProfileSchema.omit({ userId: true });
export type CreateProfileInput = z.infer<typeof createProfileSchema>;

export const updateProfileSchema = insertUserProfileSchema.partial();
export type UpdateProfileInput = z.infer<typeof updateProfileSchema>;

export const updatePeerReviewSchema = insertPeerReviewSchema.partial();
export type UpdatePeerReviewInput = z.infer<typeof updatePeerReviewSchema>;

export const addCorrectionSchema = correctionSchema;
export type AddCorrectionInput = z.infer<typeof addCorrectionSchema>;

export type CreatePeerReviewInput = Omit<InsertPeerReview, 'essayId' | 'reviewerId'>;