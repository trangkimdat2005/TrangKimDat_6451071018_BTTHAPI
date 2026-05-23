import { useState, useEffect } from 'react';
import { facebookApi } from '../services/api';
import type { FacebookComment } from '../types';
import { useAuth } from '../context/AuthContext';
import { X, Heart, EyeOff, Reply, Send, Loader2, AlertCircle, ArrowLeft } from 'lucide-react';

interface CommentsModalProps {
  postId: string;
  onClose: () => void;
}

export default function CommentsModal({ postId, onClose }: CommentsModalProps) {
  const { isAdmin } = useAuth();
  const [comments, setComments] = useState<FacebookComment[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');
  const [replyingTo, setReplyingTo] = useState<string | null>(null);
  const [replyMessage, setReplyMessage] = useState('');
  const [actionLoading, setActionLoading] = useState<string | null>(null);

  useEffect(() => {
    fetchComments();
  }, [postId]);

  const fetchComments = async () => {
    setLoading(true);
    setError('');
    try {
      const response = await facebookApi.getComments(postId, 50);
      if (response.success && response.data) {
        setComments(response.data);
      } else {
        setError(response.error?.message || 'Failed to load comments');
      }
    } catch (err: any) {
      setError(err.response?.data?.error?.message || 'Failed to load comments');
    } finally {
      setLoading(false);
    }
  };

  const handleHideComment = async (commentId: string) => {
    setActionLoading(commentId);
    try {
      const response = await facebookApi.hideComment(commentId);
      if (response.success) {
        setComments(comments.map(c => c.id === commentId ? { ...c, isHidden: true } : c));
      }
    } catch (err: any) {
      alert(err.response?.data?.error?.message || 'Failed to hide comment');
    } finally {
      setActionLoading(null);
    }
  };

  const handleReply = async (commentId: string) => {
    if (!replyMessage.trim()) return;

    setActionLoading(commentId);
    try {
      const response = await facebookApi.replyToComment(commentId, replyMessage);
      if (response.success) {
        setReplyMessage('');
        setReplyingTo(null);
        fetchComments();
      }
    } catch (err: any) {
      alert(err.response?.data?.error?.message || 'Failed to reply');
    } finally {
      setActionLoading(null);
    }
  };

  const formatDate = (dateString: string) => {
    return new Date(dateString).toLocaleDateString('vi-VN', {
      day: '2-digit',
      month: '2-digit',
      hour: '2-digit',
      minute: '2-digit',
    });
  };

  return (
    <div className="fixed inset-0 bg-black/50 flex items-center justify-center z-50 p-4">
      <div className="bg-white rounded-2xl w-full max-w-2xl max-h-[80vh] flex flex-col">
        <div className="p-4 border-b flex items-center justify-between">
          <div className="w-10"></div>
          <h2 className="text-lg font-bold text-gray-800">Comments</h2>
          <button onClick={onClose} className="p-2 hover:bg-gray-100 rounded-lg transition">
            <X className="w-5 h-5" />
          </button>
        </div>

        <div className="flex-1 overflow-y-auto p-4">
          {loading ? (
            <div className="flex items-center justify-center py-20">
              <Loader2 className="w-8 h-8 text-indigo-600 animate-spin" />
            </div>
          ) : error ? (
            <div className="bg-red-50 border border-red-200 rounded-xl p-4">
              <div className="flex items-center gap-3">
                <AlertCircle className="w-5 h-5 text-red-500" />
                <p className="text-red-600 text-sm">{error}</p>
              </div>
            </div>
          ) : comments.length === 0 ? (
            <div className="text-center py-12">
              <p className="text-gray-500">No comments found</p>
            </div>
          ) : (
            <div className="space-y-4">
              {comments.map((comment) => (
                <div
                  key={comment.id}
                  className={`p-4 rounded-xl border ${comment.isHidden ? 'bg-gray-50 opacity-60' : 'bg-gray-50'}`}
                >
                  <div className="flex items-start justify-between">
                    <div className="flex-1">
                      <div className="flex items-center gap-2 mb-1">
                        <span className="font-medium text-gray-800">{comment.fromName}</span>
                        {comment.isHidden && (
                          <span className="text-xs bg-gray-200 text-gray-600 px-2 py-0.5 rounded">Hidden</span>
                        )}
                        <span className="text-xs text-gray-400">{formatDate(comment.createdTime)}</span>
                      </div>
                      <p className="text-gray-700">{comment.message}</p>
                      <div className="flex items-center gap-1 mt-2 text-sm text-gray-500">
                        <Heart className="w-4 h-4" />
                        {comment.likeCount}
                      </div>
                    </div>

                    {isAdmin && !comment.isHidden && (
                      <div className="flex items-center gap-1">
                        <button
                          onClick={() => setReplyingTo(replyingTo === comment.id ? null : comment.id)}
                          className="p-2 hover:bg-white rounded-lg transition"
                          title="Reply"
                        >
                          <Reply className="w-4 h-4 text-gray-500" />
                        </button>
                        <button
                          onClick={() => handleHideComment(comment.id)}
                          disabled={actionLoading === comment.id}
                          className="p-2 hover:bg-white rounded-lg transition"
                          title="Hide comment"
                        >
                          {actionLoading === comment.id ? (
                            <Loader2 className="w-4 h-4 animate-spin" />
                          ) : (
                            <EyeOff className="w-4 h-4 text-gray-500" />
                          )}
                        </button>
                      </div>
                    )}
                  </div>

                  {replyingTo === comment.id && (
                    <div className="mt-3 pt-3 border-t">
                      <div className="flex gap-2">
                        <input
                          type="text"
                          value={replyMessage}
                          onChange={(e) => setReplyMessage(e.target.value)}
                          placeholder="Write a reply..."
                          className="flex-1 px-3 py-2 border border-gray-200 rounded-lg text-sm focus:ring-2 focus:ring-indigo-500 outline-none"
                          onKeyDown={(e) => {
                            if (e.key === 'Enter' && !e.shiftKey) {
                              e.preventDefault();
                              handleReply(comment.id);
                            }
                          }}
                        />
                        <button
                          onClick={() => handleReply(comment.id)}
                          disabled={actionLoading === comment.id || !replyMessage.trim()}
                          className="px-4 py-2 bg-indigo-600 text-white rounded-lg hover:bg-indigo-700 transition disabled:opacity-50"
                        >
                          {actionLoading === comment.id ? (
                            <Loader2 className="w-4 h-4 animate-spin" />
                          ) : (
                            <Send className="w-4 h-4" />
                          )}
                        </button>
                      </div>
                    </div>
                  )}
                </div>
              ))}
            </div>
          )}
        </div>
      </div>
    </div>
  );
}
