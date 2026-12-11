import { request } from "./client"

export const authApi = {
    register: (payload) => request("/auth/register", {
        method: "POST",
        body: payload,
    }),

    login: (payload) => request("/auth/login", {
        method: "POST",
        body: payload,
    }),

    me: (token, options = {}) => request("/auth/me", {
        ...options,
        token,
    }),

    deleteAccount: (token, options = {}) => request("/auth/delete", {
        ...options,
        method: "DELETE",
        token,
    }),
}
