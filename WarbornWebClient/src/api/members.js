import { buildQuery, request } from "./client"

export const membersApi = {
    list: (params = {}, options = {}) => request(`/members${buildQuery(params)}`, options),

    getById: (id, options = {}) => request(`/members/${id}`, options),
}
