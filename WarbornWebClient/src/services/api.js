const API_BASE = import.meta.env.VITE_API_BASE

const handleResponse = async (res) => {
    const data = await res.json().catch(() => null)
    if (!res.ok) {
        const message = data?.message || data?.title || `Error ${res.status}`
        throw new Error(message)
    }
    return data
}

// --- Users ---

export const registerUser = async (payload) => {
    const res = await fetch(`${API_BASE}/auth/register`, {
        method: "POST",
        headers: { "Content-type": "application/json" },
        body: JSON.stringify(payload),
    })
    return handleResponse(res)
}

export const loginUser = async (payload) => {
    const res = await fetch(`${API_BASE}/auth/login`, {
        method: "POST",
        headers: { "Content-type": "application/json" },
        body: JSON.stringify(payload),
    })
    return handleResponse(res)
}

export const deleteAccount = async (token) => {
    const res = await fetch(`${API_BASE}/auth/delete`, {
        method: "DELETE",
        headers: { Authorization: `Bearer ${token}` },
    })
    return handleResponse(res)
}

export const getMembers = async () => {
    const res = await fetch(`${API_BASE}/members`, {
    })
    return handleResponse(res)
}

// --- Clans ----

export const getClans = async () => {
    const res = await fetch(`${API_BASE}/clans`)
    return handleResponse(res)
}

export const getClanById = async (clanId) => {
    const res = await fetch(`${API_BASE}/clans/${clanId}`)
    return handleResponse(res)
}

export const createClan = async (token, name, description) => {
    const res = await fetch(`${API_BASE}/clans/create`, {
        method: "POST",
        headers: {
            "Content-Type": "application/json",
            Authorization: `Bearer ${token}`
        },
        body: JSON.stringify({ name, description })
    })
    return handleResponse(res)
}

export const joinClan = async (token, clanId) => {
    const res = await fetch(`${API_BASE}/clans/${clanId}/join`, {
        method: "POST",
        headers: { Authorization: `Bearer ${token}` }
    })
    return handleResponse(res)
}

export const leaveClan = async (token, clanId) => {
    const res = await fetch(`${API_BASE}/clans/${clanId}/leave`, {
        method: "POST",
        headers: { Authorization: `Bearer ${token}` }
    })
    return handleResponse(res)
}

export const disbandClan = async (token, clanId) => {
    const res = await fetch(`${API_BASE}/clans/${clanId}`, {
        method: "DELETE",
        headers: { Authorization: `Bearer ${token}` }
    })
    return handleResponse(res)
}

export const acceptMember = async (token, clanId, memberId) => {
    const res = await fetch(`${API_BASE}/clans/${clanId}/accept/${memberId}`, {
        method: "POST",
        headers: { Authorization: `Bearer ${token}` }
    })
    return handleResponse(res)
}

export const rejectMember = async (token, clanId, memberId) => {
    const res = await fetch(`${API_BASE}/clans/${clanId}/reject/${memberId}`, {
        method: "POST",
        headers: { Authorization: `Bearer ${token}` }
    })
    return handleResponse(res)
}

export const kickMember = async (token, clanId, memberId) => {
    const res = await fetch(`${API_BASE}/clans/${clanId}/kick/${memberId}`, {
        method: "POST",
        headers: { Authorization: `Bearer ${token}` }
    })
    return handleResponse(res)
}

export const transferLeadership = async (token, clanId, memberId) => {
    const res = await fetch(`${API_BASE}/clans/${clanId}/transfer/${memberId}`, {
        method: "POST",
        headers: { Authorization: `Bearer ${token}` }
    })
    return handleResponse(res)
}