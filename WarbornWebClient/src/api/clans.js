import { buildQuery, request } from "./client"

export const clansApi = {
    list: (params = {}, options = {}) => request(`/clans${buildQuery(params)}`, options),

    getById: (id, options = {}) => request(`/clans/${id}`, options),

    getMembers: (id, options = {}) => request(`/clans/${id}/members`, options),

    getJoinRequests: (id, token, options = {}) => request(`/clans/${id}/join-requests`, {
        ...options,
        token,
    }),

    create: (token, payload, options = {}) => request("/clans/create", {
        ...options,
        method: "POST",
        token,
        body: payload,
    }),

    join: (token, id, options = {}) => request(`/clans/${id}/join`, {
        ...options,
        method: "POST",
        token,
    }),

    leave: (token, id, options = {}) => request(`/clans/${id}/leave`, {
        ...options,
        method: "POST",
        token,
    }),

    disband: (token, id, options = {}) => request(`/clans/${id}`, {
        ...options,
        method: "DELETE",
        token,
    }),

    acceptMember: (token, id, memberId, options = {}) => request(`/clans/${id}/accept/${memberId}`, {
        ...options,
        method: "POST",
        token,
    }),

    rejectMember: (token, id, memberId, options = {}) => request(`/clans/${id}/reject/${memberId}`, {
        ...options,
        method: "POST",
        token,
    }),

    kickMember: (token, id, memberId, options = {}) => request(`/clans/${id}/kick/${memberId}`, {
        ...options,
        method: "POST",
        token,
    }),

    transferLeadership: (token, id, memberId, options = {}) => request(`/clans/${id}/transfer/${memberId}`, {
        ...options,
        method: "POST",
        token,
    }),
}
