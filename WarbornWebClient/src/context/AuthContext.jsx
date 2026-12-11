import { createContext, useContext, useState } from "react";

const AuthContext = createContext(null)

export const AuthProvider = ({ children }) => {
    const [token, setToken] = useState(() => localStorage.getItem("token"))
    const [user, setUser] = useState(() => {
        const u = localStorage.getItem("user")
        return u ? JSON.parse(u) : null
    })

    const login = (tokenValue, userData) => {
        localStorage.setItem("token", tokenValue)
        localStorage.setItem("user", JSON.stringify(userData))
        setToken(tokenValue)
        setUser(userData)
    }

    const logout = () => {
        localStorage.removeItem("token")
        localStorage.removeItem("user")
        setToken(null)
        setUser(null)
    }

    const updateUser = (newData) => {
        const updated = { ...user, ...newData }
        localStorage.setItem("user", JSON.stringify(updated))
        setUser(updated)
    }

    return (
        <AuthContext.Provider value={{ token, user, login, logout, updateUser, isLoggedIn: !!token }}>
            {children}
        </AuthContext.Provider>
    )
}

// AuthProvider and useAuth intentionally live together; the auth provider is revisited in the client refactor.
// eslint-disable-next-line react-refresh/only-export-components
export const useAuth = () => {
    return useContext(AuthContext)
}