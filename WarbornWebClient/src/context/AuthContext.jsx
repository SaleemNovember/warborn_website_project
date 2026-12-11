import { createContext, useCallback, useContext, useEffect, useMemo, useRef, useState } from "react"
import { useLocation, useNavigate } from "react-router-dom"
import { authApi } from "../api/auth"
import { UNAUTHORIZED_EVENT } from "../api/client"

const AuthContext = createContext(null)

const TOKEN_STORAGE_KEY = "token"
const USER_STORAGE_KEY = "user"

const readStoredToken = () => {
    try {
        return localStorage.getItem(TOKEN_STORAGE_KEY) || null
    } catch {
        return null
    }
}

const readStoredUser = () => {
    try {
        const raw = localStorage.getItem(USER_STORAGE_KEY)

        if (!raw) return null

        const parsed = JSON.parse(raw)

        if (parsed && typeof parsed === "object" && !Array.isArray(parsed)) {
            return parsed
        }

        localStorage.removeItem(USER_STORAGE_KEY)
        return null
    } catch {
        try {
            localStorage.removeItem(USER_STORAGE_KEY)
        } catch {
            // Storage may be unavailable; the in-memory session still works.
        }

        return null
    }
}

const persistAuth = (tokenValue, userData) => {
    try {
        localStorage.setItem(TOKEN_STORAGE_KEY, tokenValue)
        localStorage.setItem(USER_STORAGE_KEY, JSON.stringify(userData))
    } catch {
        // Storage may be unavailable; the in-memory session still works.
    }
}

const clearStoredAuth = () => {
    try {
        localStorage.removeItem(TOKEN_STORAGE_KEY)
        localStorage.removeItem(USER_STORAGE_KEY)
    } catch {
        // Ignore storage failures during logout.
    }
}

export const AuthProvider = ({ children }) => {
    const [token, setToken] = useState(readStoredToken)
    const [user, setUser] = useState(readStoredUser)
    const navigate = useNavigate()
    const location = useLocation()
    const unauthorizedHandledRef = useRef(false)

    const login = useCallback((tokenValue, userData) => {
        unauthorizedHandledRef.current = false
        persistAuth(tokenValue, userData)
        setToken(tokenValue)
        setUser(userData)
    }, [])

    const logout = useCallback(({ redirect = false } = {}) => {
        clearStoredAuth()
        setToken(null)
        setUser(null)

        if (redirect) {
            const from = `${location.pathname}${location.search}`

            navigate(
                { pathname: "/", hash: "#login-section" },
                {
                    replace: true,
                    state: from && from !== "/" ? { from } : undefined,
                }
            )
        }
    }, [location.pathname, location.search, navigate])

    const updateUser = useCallback((newData) => {
        setUser((previousUser) => {
            const updatedUser = { ...(previousUser || {}), ...newData }

            try {
                localStorage.setItem(USER_STORAGE_KEY, JSON.stringify(updatedUser))
            } catch {
                // Ignore storage failures; the in-memory user is still updated.
            }

            return updatedUser
        })
    }, [])

    const refreshUser = useCallback(async () => {
        if (!token) return null

        const currentUser = await authApi.me(token)
        updateUser(currentUser)
        return currentUser
    }, [token, updateUser])

    useEffect(() => {
        const handleUnauthorized = () => {
            if (unauthorizedHandledRef.current) return

            unauthorizedHandledRef.current = true
            logout({ redirect: true })
        }

        window.addEventListener(UNAUTHORIZED_EVENT, handleUnauthorized)

        return () => {
            window.removeEventListener(UNAUTHORIZED_EVENT, handleUnauthorized)
        }
    }, [logout])

    useEffect(() => {
        if (!token) return undefined

        const controller = new AbortController()

        authApi.me(token, { signal: controller.signal })
            .then((currentUser) => {
                if (!controller.signal.aborted) {
                    updateUser(currentUser)
                }
            })
            .catch(() => {
                // A 401 is handled by the client's unauthorized event. Other
                // failures keep the last known session instead of logging out.
            })

        return () => {
            controller.abort()
        }
    }, [token, updateUser])

    const value = useMemo(() => ({
        token,
        user,
        isLoggedIn: Boolean(token),
        login,
        logout,
        updateUser,
        refreshUser,
    }), [token, user, login, logout, updateUser, refreshUser])

    return (
        <AuthContext.Provider value={value}>
            {children}
        </AuthContext.Provider>
    )
}

// AuthProvider and useAuth intentionally live together so the context stays private.
// eslint-disable-next-line react-refresh/only-export-components
export const useAuth = () => useContext(AuthContext)
