import { useState, useEffect } from 'react';
import { useAuth } from '../context/AuthContext';
import { facebookApi } from '../services/api';
import type { FacebookPost } from '../types';
import { ThumbsUp, MessageCircle, Share2, Plus, ExternalLink, Loader2, AlertCircle } from 'lucide-react';

interface CreatePostModalProps {
  isOpen: boolean;
  onClose: () => void;
  onSuccess: () => void;
}

function CreatePostModal({ isOpen, onClose, onSuccess }: CreatePostModalProps) {
  const [message, setMessage] = useState('');
  const [link, setLink] = useState('');
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState('');

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!message.trim()) return;

    setLoading(true);
    setError('');

    try {
      const response = await facebookApi.createPost(message, link || undefined);
      if (response.success) {
        setMessage('');
        setLink('');
        onSuccess();
        onClose();
      } else {
        setError(response.error?.message || 'Failed to create post');
      }
    } catch (err: any) {
      setError(err.response?.data?.error?.message || 'Failed to create post');
    } finally {
      setLoading(false);
    }
  };

  if (!isOpen) return null;

  return (
    <div className="fixed inset-0 bg-black/50 flex items-center justify-center z-50 p-4">
      <div className="bg-white rounded-2xl w-full max-w-lg p-6">
        <h2 className="text-xl font-bold text-gray-800 mb-4">Create New Post</h2>

        {error && (
          <div className="bg-red-50 border border-red-200 rounded-lg p-4 flex items-center gap-3 mb-4">
            <AlertCircle className="w-5 h-5 text-red-500" />
            <p className="text-red-600 text-sm">{error}</p>
          </div>
        )}

        <form onSubmit={handleSubmit} className="space-y-4">
          <div>
            <label className="block text-sm font-medium text-gray-700 mb-2">Message</label>
            <textarea
              value={message}
              onChange={(e) => setMessage(e.target.value)}
              className="w-full px-4 py-3 border border-gray-200 rounded-xl focus:ring-2 focus:ring-indigo-500 focus:border-transparent outline-none resize-none"
              rows={4}
              placeholder="What's on your mind?"
              required
            />
          </div>

          <div>
            <label className="block text-sm font-medium text-gray-700 mb-2">Link (optional)</label>
            <input
              type="url"
              value={link}
              onChange={(e) => setLink(e.target.value)}
              className="w-full px-4 py-3 border border-gray-200 rounded-xl focus:ring-2 focus:ring-indigo-500 focus:border-transparent outline-none"
              placeholder="https://example.com"
            />
          </div>

          <div className="flex gap-3 pt-2">
            <button
              type="button"
              onClick={onClose}
              className="flex-1 px-4 py-3 border border-gray-200 text-gray-700 rounded-xl hover:bg-gray-50 transition"
            >
              Cancel
            </button>
            <button
              type="submit"
              disabled={loading || !message.trim()}
              className="flex-1 bg-indigo-600 hover:bg-indigo-700 text-white font-medium py-3 px-4 rounded-xl transition disabled:opacity-50 flex items-center justify-center gap-2"
            >
              {loading ? <Loader2 className="w-5 h-5 animate-spin" /> : 'Post'}
            </button>
          </div>
        </form>
      </div>
    </div>
  );
}

interface PostCardProps {
  post: FacebookPost;
  onViewComments: (postId: string) => void;
}

function PostCard({ post, onViewComments }: PostCardProps) {
  const formatDate = (dateString: string) => {
    return new Date(dateString).toLocaleDateString('vi-VN', {
      day: '2-digit',
      month: '2-digit',
      year: 'numeric',
      hour: '2-digit',
      minute: '2-digit',
    });
  };

  return (
    <div className="bg-white rounded-2xl shadow-sm border border-gray-100 overflow-hidden hover:shadow-md transition">
      {post.fullPicture && (
        <img src={post.fullPicture} alt="" className="w-full h-48 object-cover" />
      )}
      <div className="p-5">
        <p className="text-gray-800 mb-3 whitespace-pre-wrap">
          {post.message || post.story || 'No content'}
        </p>
        <p className="text-xs text-gray-400 mb-4">{formatDate(post.createdTime)}</p>
        <div className="flex items-center gap-6 text-gray-500 text-sm border-t pt-4">
          <span className="flex items-center gap-1.5">
            <ThumbsUp className="w-4 h-4" />
            {post.likes}
          </span>
          <button
            onClick={() => onViewComments(post.id)}
            className="flex items-center gap-1.5 hover:text-indigo-600 transition"
          >
            <MessageCircle className="w-4 h-4" />
            {post.comments}
          </button>
          <span className="flex items-center gap-1.5">
            <Share2 className="w-4 h-4" />
            {post.shares}
          </span>
          {post.permalinkUrl && (
            <a
              href={post.permalinkUrl}
              target="_blank"
              rel="noopener noreferrer"
              className="ml-auto flex items-center gap-1.5 text-indigo-600 hover:underline"
            >
              <ExternalLink className="w-4 h-4" />
              View
            </a>
          )}
        </div>
      </div>
    </div>
  );
}

export default function Posts() {
  const { isAdmin } = useAuth();
  const [posts, setPosts] = useState<FacebookPost[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');
  const [showModal, setShowModal] = useState(false);

  const fetchPosts = async () => {
    setLoading(true);
    setError('');
    try {
      const response = await facebookApi.getPosts(20);
      if (response.success && response.data) {
        setPosts(response.data);
      } else {
        setError(response.error?.message || 'Failed to load posts');
      }
    } catch (err: any) {
      setError(err.response?.data?.error?.message || 'Failed to load posts. Please check your Facebook configuration.');
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    fetchPosts();
  }, []);

  const handleViewComments = (postId: string) => {
    window.dispatchEvent(new CustomEvent('openComments', { detail: { postId } }));
  };

  return (
    <div>
      <div className="flex items-center justify-between mb-6">
        <h2 className="text-xl font-bold text-gray-800">Posts</h2>
        <div className="flex items-center gap-3">
          <button
            onClick={fetchPosts}
            className="px-4 py-2 text-indigo-600 border border-indigo-200 rounded-lg hover:bg-indigo-50 transition"
          >
            Refresh
          </button>
          {isAdmin && (
            <button
              onClick={() => setShowModal(true)}
              className="px-4 py-2 bg-indigo-600 text-white rounded-lg hover:bg-indigo-700 transition flex items-center gap-2"
            >
              <Plus className="w-4 h-4" />
              Create Post
            </button>
          )}
        </div>
      </div>

      {loading ? (
        <div className="flex items-center justify-center py-20">
          <Loader2 className="w-8 h-8 text-indigo-600 animate-spin" />
        </div>
      ) : error ? (
        <div className="bg-red-50 border border-red-200 rounded-xl p-6">
          <div className="flex items-center gap-3 mb-2">
            <AlertCircle className="w-6 h-6 text-red-500" />
            <p className="text-red-600 font-medium">Error Loading Posts</p>
          </div>
          <p className="text-red-500 text-sm ml-9">{error}</p>
          <p className="text-gray-500 text-sm mt-4 ml-9">
            Make sure you have configured Facebook credentials in the .env file.
          </p>
        </div>
      ) : posts.length === 0 ? (
        <div className="bg-gray-50 rounded-xl p-12 text-center">
          <p className="text-gray-500">No posts found. Create your first post!</p>
        </div>
      ) : (
        <div className="grid grid-cols-1 md:grid-cols-2 lg:grid-cols-3 gap-6">
          {posts.map((post) => (
            <PostCard key={post.id} post={post} onViewComments={handleViewComments} />
          ))}
        </div>
      )}

      <CreatePostModal
        isOpen={showModal}
        onClose={() => setShowModal(false)}
        onSuccess={fetchPosts}
      />
    </div>
  );
}
